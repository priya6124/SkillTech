using SkillTech.Server.Shared.Contracts;

namespace SkillTech.Server.Modules.Scheduling.API;

/// <summary>
/// Composition entry point for the Scheduling module (cohorts, training sessions, attendance, calendar).
/// </summary>
public sealed class SchedulingModule : IModuleInstaller
{
    public void Install(IServiceCollection services, IConfiguration configuration)
    {
        // Register Scheduling Application and Infrastructure services here.
    }
}
