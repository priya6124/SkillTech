namespace SkillTech.Server.Modules.Identity.Domain;

/// <summary>
/// Approval lifecycle state for trainer account applications.
/// </summary>
public enum TrainerApprovalStatus
{
    None = 0,
    Pending = 1,
    Approved = 2,
    Rejected = 3
}

