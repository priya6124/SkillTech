namespace SkillTech.Server.Modules.Identity.Application;

/// <summary>
/// Strongly typed JWT configuration bound from configuration section "Jwt".
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "SkillTech.Server";
    public string Audience { get; set; } = "SkillTech.Client";
    public string SigningKey { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 7;
}
