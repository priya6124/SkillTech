using SkillTech.Server.Shared.Contracts;

namespace SkillTech.Server.Modules.Student.API;

/// <summary>
/// Composition entry point for the Student module (profiles, guardian mappings, preferences).
/// </summary>
public sealed class StudentModule : IModuleInstaller
{
    public void Install(IServiceCollection services, IConfiguration configuration)
    {
        // Register Student Application and Infrastructure services here.
    }
}
