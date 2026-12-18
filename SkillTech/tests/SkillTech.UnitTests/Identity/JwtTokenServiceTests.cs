using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using SkillTech.Server.Modules.Identity.Application;
using SkillTech.Server.Modules.Identity.Domain;
using SkillTech.Server.Modules.Identity.Infrastructure;
using SkillTech.Server.Shared.Clock;

namespace SkillTech.UnitTests.Identity;

public class JwtTokenServiceTests
{
    [Fact]
    public void CreateAccessToken_ShouldContainUserClaimsAndRoles()
    {
        var options = Options.Create(new JwtOptions
        {
            Issuer = "SkillTech.Server",
            Audience = "SkillTech.Client",
            SigningKey = "TEST-SIGNING-KEY-AT-LEAST-32-CHARACTERS-LONG",
            AccessTokenMinutes = 15,
            RefreshTokenDays = 7
        });

        var service = new JwtTokenService(options, new SystemClock());
        var user = new ApplicationUser
        {
            Id = "user-123",
            Email = "student@skilltech.local",
            DisplayName = "Test Student"
        };

        var (token, expiresAt) = service.CreateAccessToken(user, [RoleNames.Student]);

        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.True(expiresAt > DateTimeOffset.UtcNow);

        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.Equal("user-123", parsed.Subject);
        Assert.Contains(parsed.Claims, c => c.Type == ClaimTypes.Role && c.Value == RoleNames.Student);
    }

    [Fact]
    public void HashToken_ShouldBeDeterministicAndNotEqualRawToken()
    {
        var options = Options.Create(new JwtOptions
        {
            SigningKey = "TEST-SIGNING-KEY-AT-LEAST-32-CHARACTERS-LONG"
        });
        var service = new JwtTokenService(options, new SystemClock());

        var raw1 = service.GenerateRefreshToken();
        var raw2 = service.GenerateRefreshToken();

        Assert.NotEqual(raw1, raw2);
        var hash1 = service.HashToken(raw1);
        Assert.Equal(hash1, service.HashToken(raw1));
        Assert.NotEqual(raw1, hash1);
    }
}
