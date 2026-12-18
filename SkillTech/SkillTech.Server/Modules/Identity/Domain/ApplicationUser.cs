using Microsoft.AspNetCore.Identity;

namespace SkillTech.Server.Modules.Identity.Domain;

/// <summary>
/// Platform user entity extending ASP.NET Core IdentityUser.
/// </summary>
public class ApplicationUser : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public string TimeZoneId { get; set; } = "UTC";
    public DateTimeOffset? ContactVerifiedAtUtc { get; set; }
    public TrainerApprovalStatus TrainerApprovalStatus { get; set; } = TrainerApprovalStatus.None;
    public DateTimeOffset? TrainerReviewedAtUtc { get; set; }
    public string? TrainerReviewedByUserId { get; set; }
    public string? TrainerRejectionReason { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
}
