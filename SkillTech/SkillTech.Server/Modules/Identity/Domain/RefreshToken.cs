namespace SkillTech.Server.Modules.Identity.Domain;

/// <summary>
/// Persisted hashed refresh token supporting rotation and reuse detection.
/// </summary>
public class RefreshToken
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string TokenHash { get; set; } = string.Empty;
    public Guid TokenFamilyId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public DateTimeOffset? RevokedAtUtc { get; set; }
    public string? ReplacedByTokenHash { get; set; }
    public string? RevokedReason { get; set; }

    public bool IsExpired(DateTimeOffset utcNow) => utcNow >= ExpiresAtUtc;
    public bool IsActive(DateTimeOffset utcNow) => RevokedAtUtc is null && !IsExpired(utcNow);
}
