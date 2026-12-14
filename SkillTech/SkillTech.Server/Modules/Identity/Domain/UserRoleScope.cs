namespace SkillTech.Server.Modules.Identity.Domain;

/// <summary>
/// Optional resource/branch scope for a user's role assignment (e.g., Branch or Tenant scope).
/// </summary>
public class UserRoleScope
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public string ScopeType { get; set; } = string.Empty;
    public string ScopeId { get; set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; set; }
}
