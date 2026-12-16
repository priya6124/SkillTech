using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using SkillTech.Server.Modules.Identity.Application;
using SkillTech.Server.Modules.Identity.Domain;
using SkillTech.Server.Shared.Clock;

namespace SkillTech.Server.Modules.Identity.Infrastructure;

/// <summary>
/// Deterministically seeds platform roles (Admin, Trainer, Student, Support) on startup
/// and optionally provisions an initial Admin account from secure configuration (User Secrets / env vars).
/// </summary>
public sealed class IdentityRoleSeeder : IHostedService
{
    private static readonly SemaphoreSlim SeedLock = new(1, 1);

    private static readonly IReadOnlyDictionary<string, string> RoleDescriptions =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [RoleNames.Admin] = "Platform administrator role",
            [RoleNames.Trainer] = "Approved trainer role",
            [RoleNames.Student] = "Default learner role",
            [RoleNames.Support] = "Platform support role"
        };

    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<IdentityRoleSeeder> _logger;

    public IdentityRoleSeeder(IServiceProvider serviceProvider, ILogger<IdentityRoleSeeder> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await SeedLock.WaitAsync(cancellationToken);
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var adminSeedOptions = scope.ServiceProvider.GetRequiredService<IOptions<AdminSeedOptions>>().Value;
            var clock = scope.ServiceProvider.GetRequiredService<IClock>();

            await SeedRolesAsync(roleManager);
            await ProvisionInitialAdminAsync(userManager, adminSeedOptions, clock);
        }
        finally
        {
            SeedLock.Release();
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task SeedRolesAsync(RoleManager<ApplicationRole> roleManager)
    {
        foreach (var roleName in RoleNames.All)
        {
            if (await roleManager.RoleExistsAsync(roleName))
            {
                continue;
            }

            RoleDescriptions.TryGetValue(roleName, out var description);
            var result = await roleManager.CreateAsync(new ApplicationRole(roleName, description));
            if (!result.Succeeded)
            {
                _logger.LogWarning("Failed to seed role {RoleName}: {Errors}",
                    roleName,
                    string.Join("; ", result.Errors.Select(e => e.Description)));
            }
        }
    }

    private async Task ProvisionInitialAdminAsync(
        UserManager<ApplicationUser> userManager,
        AdminSeedOptions options,
        IClock clock)
    {
        if (string.IsNullOrWhiteSpace(options.Email) || string.IsNullOrWhiteSpace(options.Password))
        {
            _logger.LogInformation(
                "Initial Admin provisioning skipped because '{Section}:Email' or '{Section}:Password' is not configured.",
                AdminSeedOptions.SectionName,
                AdminSeedOptions.SectionName);
            return;
        }

        var normalizedEmail = options.Email.Trim().ToLowerInvariant();
        var adminUser = await userManager.FindByEmailAsync(normalizedEmail);
        var now = clock.UtcNow;

        if (adminUser is null)
        {
            adminUser = new ApplicationUser
            {
                UserName = normalizedEmail,
                Email = normalizedEmail,
                DisplayName = string.IsNullOrWhiteSpace(options.DisplayName)
                    ? "SkillTech Administrator"
                    : options.DisplayName.Trim(),
                TimeZoneId = "UTC",
                IsActive = true,
                EmailConfirmed = true,
                ContactVerifiedAtUtc = now,
                TrainerApprovalStatus = TrainerApprovalStatus.None,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            var createResult = await userManager.CreateAsync(adminUser, options.Password);
            if (!createResult.Succeeded)
            {
                _logger.LogError(
                    "Failed to provision initial Admin account for {Email}: {Errors}",
                    normalizedEmail,
                    string.Join("; ", createResult.Errors.Select(e => e.Description)));
                return;
            }
        }

        if (!await userManager.IsInRoleAsync(adminUser, RoleNames.Admin))
        {
            var roleResult = await userManager.AddToRoleAsync(adminUser, RoleNames.Admin);
            if (!roleResult.Succeeded)
            {
                _logger.LogError(
                    "Failed to assign Admin role to {Email}: {Errors}",
                    normalizedEmail,
                    string.Join("; ", roleResult.Errors.Select(e => e.Description)));
                return;
            }
        }

        _logger.LogInformation("Initial Admin account ensured for {Email}.", normalizedEmail);
    }
}
