using Microsoft.AspNetCore.Identity;

namespace SkillTech.Server.Modules.Identity.Domain;

/// <summary>
/// Platform role entity extending ASP.NET Core IdentityRole.
/// </summary>
public class ApplicationRole : IdentityRole
{
    public ApplicationRole()
    {
    }

    public ApplicationRole(string roleName, string? description = null)
        : base(roleName)
    {
        Description = description;
    }

    public string? Description { get; set; }
}
