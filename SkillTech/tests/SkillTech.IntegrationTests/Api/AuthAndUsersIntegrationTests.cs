using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SkillTech.Server.Models;
using SkillTech.Server.Modules.Identity.Application;
using SkillTech.Server.Modules.Identity.Domain;
using SkillTech.Server.Modules.Identity.Infrastructure;

namespace SkillTech.IntegrationTests.Api;

public sealed class InMemoryTestTokenNotifier : IIdentityTokenNotifier
{
    public ConcurrentDictionary<string, string> PasswordResetTokens { get; } = new(StringComparer.OrdinalIgnoreCase);
    public ConcurrentDictionary<string, string> ContactVerificationTokens { get; } = new(StringComparer.OrdinalIgnoreCase);

    public Task SendPasswordResetAsync(ApplicationUser user, string resetToken, CancellationToken cancellationToken = default)
    {
        if (user.Email is not null)
        {
            PasswordResetTokens[user.Email] = resetToken;
        }
        return Task.CompletedTask;
    }

    public Task SendContactVerificationAsync(ApplicationUser user, string verificationToken, CancellationToken cancellationToken = default)
    {
        if (user.Email is not null)
        {
            ContactVerificationTokens[user.Email] = verificationToken;
        }
        return Task.CompletedTask;
    }
}

public sealed class SkillTechWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    public InMemoryTestTokenNotifier TokenNotifier { get; } = new();

    public SkillTechWebApplicationFactory()
    {
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<IdentityDbContext>>();
            services.RemoveAll<DbContextOptions<IdentityDbContext>>();
            services.AddDbContext<IdentityDbContext>(options =>
                options.UseSqlite(_connection));

            services.RemoveAll<IIdentityTokenNotifier>();
            services.AddSingleton<IIdentityTokenNotifier>(TokenNotifier);

            using var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            db.Database.EnsureCreated();
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
        }
    }
}

public class AuthAndUsersIntegrationTests : IClassFixture<SkillTechWebApplicationFactory>
{
    private readonly SkillTechWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public AuthAndUsersIntegrationTests(SkillTechWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Register_Login_RefreshRotation_ReuseDetection_And_Logout_WorkEndToEnd()
    {
        var email = $"student.{Guid.NewGuid():N}@skilltech.local";
        var registerRequest = new RegisterRequest(email, "StrongPass1!", "Test Student", "+15550100", "UTC");

        // 1. Register -> always assigns Student role
        var registerResponse = await _client.PostAsJsonAsync("/api/v1/auth/register", registerRequest);
        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

        var registerBody = await registerResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>();
        Assert.NotNull(registerBody);
        Assert.Equal(email, registerBody.Data.User.Email);
        Assert.Contains(RoleNames.Student, registerBody.Data.User.Roles);
        Assert.DoesNotContain(RoleNames.Admin, registerBody.Data.User.Roles);

        // 2. Verify contact using captured token
        Assert.True(_factory.TokenNotifier.ContactVerificationTokens.TryGetValue(email, out var verifyToken));
        var verifyResp = await _client.PostAsJsonAsync("/api/v1/auth/verify-contact", new VerifyContactRequest(email, verifyToken!));
        Assert.Equal(HttpStatusCode.OK, verifyResp.StatusCode);

        // 3. Login with wrong password -> 401 ProblemDetails from GlobalExceptionMiddleware
        var badLoginResp = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, "WrongPass1!"));
        Assert.Equal(HttpStatusCode.Unauthorized, badLoginResp.StatusCode);
        Assert.StartsWith("application/problem+json", badLoginResp.Content.Headers.ContentType?.MediaType);
        using var problemDoc = await JsonDocument.ParseAsync(await badLoginResp.Content.ReadAsStreamAsync());
        Assert.Equal("INVALID_CREDENTIALS", problemDoc.RootElement.GetProperty("code").GetString());
        Assert.True(problemDoc.RootElement.TryGetProperty("traceId", out _));

        // 4. Login with valid password
        var loginResp = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, "StrongPass1!"));
        Assert.Equal(HttpStatusCode.OK, loginResp.StatusCode);
        var loginBody = await loginResp.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>();
        Assert.NotNull(loginBody);

        // 5. Refresh token rotation
        var refresh1 = loginBody.Data.RefreshToken;
        var refreshResp = await _client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(refresh1));
        Assert.Equal(HttpStatusCode.OK, refreshResp.StatusCode);
        var refreshBody = await refreshResp.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>();
        Assert.NotNull(refreshBody);
        var refresh2 = refreshBody.Data.RefreshToken;
        Assert.NotEqual(refresh1, refresh2);

        // 6. Reuse detection: replaying refresh1 must fail (401) and revoke refresh2 in the same family
        var replayResp = await _client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(refresh1));
        Assert.Equal(HttpStatusCode.Unauthorized, replayResp.StatusCode);

        var postReplayResp = await _client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(refresh2));
        Assert.Equal(HttpStatusCode.Unauthorized, postReplayResp.StatusCode);

        // 7. Forgot & Reset Password + Logout
        var forgotResp = await _client.PostAsJsonAsync("/api/v1/auth/forgot-password", new ForgotPasswordRequest(email));
        Assert.Equal(HttpStatusCode.Accepted, forgotResp.StatusCode);
        Assert.True(_factory.TokenNotifier.PasswordResetTokens.TryGetValue(email, out var resetToken));

        var resetResp = await _client.PostAsJsonAsync("/api/v1/auth/reset-password", new ResetPasswordRequest(email, resetToken!, "NewStrongPass2!"));
        Assert.Equal(HttpStatusCode.OK, resetResp.StatusCode);

        var newLoginResp = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, "NewStrongPass2!"));
        Assert.Equal(HttpStatusCode.OK, newLoginResp.StatusCode);
        var newLoginBody = await newLoginResp.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>();
        Assert.NotNull(newLoginBody);

        using var authClient = _factory.CreateClient();
        authClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", newLoginBody.Data.AccessToken);
        var logoutResp = await authClient.PostAsJsonAsync("/api/v1/auth/logout", new LogoutRequest(newLoginBody.Data.RefreshToken));
        Assert.Equal(HttpStatusCode.NoContent, logoutResp.StatusCode);
    }

    [Fact]
    public async Task UsersEndpoints_ShouldEnforceAuthenticationRoleAndOwnershipPolicies()
    {
        // 1. Unauthenticated access -> 401
        var unauthResp = await _client.GetAsync("/api/v1/users");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthResp.StatusCode);

        // 2. Register two students
        var email1 = $"s1.{Guid.NewGuid():N}@skilltech.local";
        var email2 = $"s2.{Guid.NewGuid():N}@skilltech.local";

        var r1 = await (await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest(email1, "StrongPass1!", "Student One"))).Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>();
        var r2 = await (await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest(email2, "StrongPass1!", "Student Two"))).Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>();
        Assert.NotNull(r1);
        Assert.NotNull(r2);

        using var studentClient = _factory.CreateClient();
        studentClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", r1.Data.AccessToken);

        // Student cannot list all users (Admin only) -> 403
        var listAsStudent = await studentClient.GetAsync("/api/v1/users");
        Assert.Equal(HttpStatusCode.Forbidden, listAsStudent.StatusCode);

        // Student can read own profile -> 200
        var ownProfile = await studentClient.GetAsync($"/api/v1/users/{r1.Data.User.Id}");
        Assert.Equal(HttpStatusCode.OK, ownProfile.StatusCode);

        // Student cannot read another student's profile (IDOR protection) -> 403
        var otherProfile = await studentClient.GetAsync($"/api/v1/users/{r2.Data.User.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, otherProfile.StatusCode);

        // 3. Promote a test Admin user directly in test scope (simulating provisioned Admin)
        var adminEmail = $"admin.{Guid.NewGuid():N}@skilltech.local";
        var adminReg = await (await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest(adminEmail, "StrongPass1!", "Admin User"))).Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>();
        Assert.NotNull(adminReg);

        using (var scope = _factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var adminUser = await userManager.FindByIdAsync(adminReg.Data.User.Id);
            Assert.NotNull(adminUser);
            await userManager.AddToRoleAsync(adminUser!, RoleNames.Admin);
        }

        var adminLogin = await (await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(adminEmail, "StrongPass1!"))).Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>();
        Assert.NotNull(adminLogin);

        using var adminClient = _factory.CreateClient();
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminLogin.Data.AccessToken);

        var listAsAdmin = await adminClient.GetAsync("/api/v1/users");
        Assert.Equal(HttpStatusCode.OK, listAsAdmin.StatusCode);

        // Admin deactivates Student 2 -> Student 2 can no longer log in
        var deactivateResp = await adminClient.PatchAsJsonAsync($"/api/v1/users/{r2.Data.User.Id}/status", new UpdateUserStatusRequest(false));
        Assert.Equal(HttpStatusCode.OK, deactivateResp.StatusCode);

        var deactivatedLogin = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email2, "StrongPass1!"));
        Assert.Equal(HttpStatusCode.Unauthorized, deactivatedLogin.StatusCode);

        // 4. Invalid / tampered JWT bearer token -> 401 Unauthorized
        using var tamperedClient = _factory.CreateClient();
        tamperedClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "eyJhbGciOiJIUzI1NiJ9.invalid.signature");
        var tamperedResp = await tamperedClient.GetAsync("/api/v1/users");
        Assert.Equal(HttpStatusCode.Unauthorized, tamperedResp.StatusCode);
    }
}
