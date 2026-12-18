namespace SkillTech.Server.Modules.Identity.Domain;

/// <summary>
/// Standard platform role names defined in the Functional Requirements Specification.
/// </summary>
public static class RoleNames
{
    public const string Admin = "Admin";
    public const string Trainer = "Trainer";
    public const string Student = "Student";
    public const string Support = "Support";

    public static readonly IReadOnlyList<string> All =
    [
        Admin,
        Trainer,
        Student,
        Support
    ];
}
