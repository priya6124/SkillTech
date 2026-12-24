using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SkillTech.Server.Extensions;
using SkillTech.Server.Modules.Identity.Application;
using SkillTech.Server.Modules.Identity.Domain;
using SkillTech.Server.Modules.Identity.Infrastructure;
using SkillTech.Server.Shared.Contracts;
using SkillTech.Server.Shared.Errors;

namespace SkillTech.UnitTests.Identity;

public class RoleBasedAuthTests
{
    private sealed class MutableCurrentUser : ICurrentUser
    {
        public bool IsAuthenticated { get; set; }
        public string? UserId { get; set; }
        public IReadOnlyCollection<string> Roles { get; set; } = [];
    }

    private static ServiceProvider BuildServiceProvider(
        IDictionary<string, string?>? extraConfig = null,
        MutableCurrentUser? currentUser = null)
    {
        var configValues = new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = "SkillTech.Server",
            ["Jwt:Audience"] = "SkillTech.Client",
            ["Jwt:SigningKey"] = "TEST-SIGNING-KEY-AT-LEAST-32-CHARACTERS-LONG",
            ["Jwt:AccessTokenMinutes"] = "15",
            ["Jwt:RefreshTokenDays"] = "7"
        };

        if (extraConfig is not null)
        {
            foreach (var kvp in extraConfig)
            {
                configValues[kvp.Key] = kvp.Value;
            }
        }

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configValues)
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSkillTechServices(configuration);

        if (currentUser is not null)
        {
            var currentUserDescriptor = services.Single(d => d.ServiceType == typeof(ICurrentUser));
            services.Remove(currentUserDescriptor);
            services.AddSingleton<ICurrentUser>(currentUser);
        }

        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task Seeder_ShouldCreateAllRoles_AndProvisionAdminWhenConfigured()
    {
        var unconfiguredEmail = $"no-admin-{Guid.NewGuid():N}@skilltech.local";
        using var spNoAdmin = BuildServiceProvider();
        var seederNoAdmin = spNoAdmin.GetServices<IHostedService>()
            .OfType<IdentityRoleSeeder>()
            .Single();
        await seederNoAdmin.StartAsync(CancellationToken.None);

        using (var scope = spNoAdmin.CreateScope())
        {
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            Assert.True(await roleManager.RoleExistsAsync(RoleNames.Admin));
            Assert.True(await roleManager.RoleExistsAsync(RoleNames.Trainer));
            Assert.True(await roleManager.RoleExistsAsync(RoleNames.Student));
            Assert.Null(await userManager.FindByEmailAsync(unconfiguredEmail));
        }

        var adminEmail = $"seed-admin-{Guid.NewGuid():N}@skilltech.local";
        using var spWithAdmin = BuildServiceProvider(new Dictionary<string, string?>
        {
            ["SeedAdmin:Email"] = adminEmail,
            ["SeedAdmin:Password"] = "AdminPass123!",
            ["SeedAdmin:DisplayName"] = "Platform Admin"
        });
        var seederWithAdmin = spWithAdmin.GetServices<IHostedService>()
            .OfType<IdentityRoleSeeder>()
            .Single();
        await seederWithAdmin.StartAsync(CancellationToken.None);

        using (var scope = spWithAdmin.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var admin = await userManager.FindByEmailAsync(adminEmail);
            Assert.NotNull(admin);
            Assert.True(await userManager.IsInRoleAsync(admin!, RoleNames.Admin));
        }
    }

    [Fact]
    public async Task StudentAndTrainerRegistrationAndLogin_ShouldEnforceRoleAndApprovalWorkflow()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var adminEmail = $"admin.{suffix}@skilltech.local";
        var studentEmail = $"student.{suffix}@skilltech.local";
        var trainerEmail = $"trainer.{suffix}@skilltech.local";
        var rejectedEmail = $"rejected.{suffix}@skilltech.local";

        var currentUser = new MutableCurrentUser();
        using var sp = BuildServiceProvider(new Dictionary<string, string?>
        {
            ["SeedAdmin:Email"] = adminEmail,
            ["SeedAdmin:Password"] = "AdminPass123!"
        }, currentUser);

        var seeder = sp.GetServices<IHostedService>()
            .OfType<IdentityRoleSeeder>()
            .Single();
        await seeder.StartAsync(CancellationToken.None);

        using var scope = sp.CreateScope();
        var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var userManagement = scope.ServiceProvider.GetRequiredService<IUserManagementService>();

        // 1. Student registration -> Student role + JWT
        var studentReg = await authService.RegisterStudentAsync(
            new RegisterRequest(studentEmail, "StudentPass1!", "Test Student"));
        Assert.Contains(RoleNames.Student, studentReg.User.Roles);
        Assert.DoesNotContain(RoleNames.Trainer, studentReg.User.Roles);
        Assert.DoesNotContain(RoleNames.Admin, studentReg.User.Roles);
        Assert.Equal(nameof(TrainerApprovalStatus.None), studentReg.User.TrainerApprovalStatus);
        Assert.False(string.IsNullOrWhiteSpace(studentReg.AccessToken));

        // 2. Student login succeeds on Student endpoint, fails on Trainer endpoint
        var studentLogin = await authService.LoginStudentAsync(new LoginRequest(studentEmail, "StudentPass1!"));
        Assert.Contains(RoleNames.Student, studentLogin.User.Roles);

        var studentOnTrainerEx = await Assert.ThrowsAsync<AppException>(() =>
            authService.LoginTrainerAsync(new LoginRequest(studentEmail, "StudentPass1!")));
        Assert.Equal(ErrorType.Forbidden, studentOnTrainerEx.Error.Type);

        // 3. Trainer registration -> Pending, no Trainer role
        var trainerReg = await authService.RegisterTrainerAsync(
            new RegisterRequest(trainerEmail, "TrainerPass1!", "Test Trainer"));
        Assert.Equal(nameof(TrainerApprovalStatus.Pending), trainerReg.User.TrainerApprovalStatus);
        Assert.Empty(trainerReg.User.Roles);

        // 4. Pending trainer cannot log in via Trainer or general login
        var pendingTrainerEx = await Assert.ThrowsAsync<AppException>(() =>
            authService.LoginTrainerAsync(new LoginRequest(trainerEmail, "TrainerPass1!")));
        Assert.Equal(ErrorType.Forbidden, pendingTrainerEx.Error.Type);
        Assert.Equal(ErrorCodes.TrainerNotApproved, pendingTrainerEx.Error.Code);

        var pendingGeneralEx = await Assert.ThrowsAsync<AppException>(() =>
            authService.LoginAsync(new LoginRequest(trainerEmail, "TrainerPass1!")));
        Assert.Equal(ErrorType.Forbidden, pendingGeneralEx.Error.Type);

        // 5. Admin logs in and approves trainer
        var adminLogin = await authService.LoginAsync(new LoginRequest(adminEmail, "AdminPass123!"));
        Assert.Contains(RoleNames.Admin, adminLogin.User.Roles);

        currentUser.IsAuthenticated = true;
        currentUser.UserId = adminLogin.User.Id;
        currentUser.Roles = [RoleNames.Admin];

        var approvedTrainer = await userManagement.ApproveTrainerAsync(trainerReg.User.Id);
        Assert.Equal(nameof(TrainerApprovalStatus.Approved), approvedTrainer.TrainerApprovalStatus);
        Assert.Contains(RoleNames.Trainer, approvedTrainer.Roles);

        // 6. Approved trainer login succeeds on Trainer endpoint, fails on Student endpoint
        var trainerLogin = await authService.LoginTrainerAsync(new LoginRequest(trainerEmail, "TrainerPass1!"));
        Assert.Contains(RoleNames.Trainer, trainerLogin.User.Roles);

        var trainerOnStudentEx = await Assert.ThrowsAsync<AppException>(() =>
            authService.LoginStudentAsync(new LoginRequest(trainerEmail, "TrainerPass1!")));
        Assert.Equal(ErrorType.Forbidden, trainerOnStudentEx.Error.Type);

        // 7. Refresh token rotation & logout revocation
        var refreshed = await authService.RefreshAsync(new RefreshTokenRequest(trainerLogin.RefreshToken));
        Assert.NotEqual(trainerLogin.RefreshToken, refreshed.RefreshToken);

        await authService.LogoutAsync(new LogoutRequest(refreshed.RefreshToken));
        var postLogoutEx = await Assert.ThrowsAsync<AppException>(() =>
            authService.RefreshAsync(new RefreshTokenRequest(refreshed.RefreshToken)));
        Assert.Equal(ErrorType.Unauthorized, postLogoutEx.Error.Type);

        // 8. Admin rejects another trainer -> no Trainer role
        var rejectedReg = await authService.RegisterTrainerAsync(
            new RegisterRequest(rejectedEmail, "TrainerPass1!", "Rejected Trainer"));
        var rejectedTrainer = await userManagement.RejectTrainerAsync(
            rejectedReg.User.Id,
            new RejectTrainerRequest("Insufficient credentials"));
        Assert.Equal(nameof(TrainerApprovalStatus.Rejected), rejectedTrainer.TrainerApprovalStatus);
        Assert.DoesNotContain(RoleNames.Trainer, rejectedTrainer.Roles);

        var rejectedLoginEx = await Assert.ThrowsAsync<AppException>(() =>
            authService.LoginTrainerAsync(new LoginRequest(rejectedEmail, "TrainerPass1!")));
        Assert.Equal(ErrorType.Forbidden, rejectedLoginEx.Error.Type);

        // 9. Admin can query all trainers (excluding Student/Admin) and filter by approval status
        var allTrainers = await userManagement.GetTrainersAsync(pageSize: 100);
        Assert.Contains(allTrainers, t => t.Email == trainerEmail && t.TrainerApprovalStatus == nameof(TrainerApprovalStatus.Approved));
        Assert.Contains(allTrainers, t => t.Email == rejectedEmail && t.TrainerApprovalStatus == nameof(TrainerApprovalStatus.Rejected));
        Assert.DoesNotContain(allTrainers, t => t.Email == studentEmail || t.Email == adminEmail);

        var approvedOnly = await userManagement.GetTrainersAsync(TrainerApprovalStatus.Approved, pageSize: 100);
        Assert.Contains(approvedOnly, t => t.Email == trainerEmail);
        Assert.DoesNotContain(approvedOnly, t => t.Email == rejectedEmail);
    }
}
