using SkillTech.Server.Shared.Contracts;

namespace SkillTech.Server.Modules.Location.API;

/// <summary>
/// Composition entry point for the Location module (training centers, rooms, equipment, operating hours, blackouts).
/// </summary>
public sealed class LocationModule : IModuleInstaller
{
    public void Install(IServiceCollection services, IConfiguration configuration)
    {
        // Register Location Application and Infrastructure services here.
    }
}
