namespace SkillTech.Server.Modules.Identity.Application;

/// <summary>
/// Strongly typed initial administrator provisioning settings bound from configuration section "SeedAdmin".
/// Credentials must be supplied via User Secrets, environment variables, or a secret store.
/// </summary>
public sealed class AdminSeedOptions
{
    public const string SectionName = "SeedAdmin";

    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string DisplayName { get; set; } = "SkillTech Administrator";
}

