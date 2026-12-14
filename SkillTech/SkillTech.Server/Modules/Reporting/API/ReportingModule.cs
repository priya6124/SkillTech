using SkillTech.Server.Shared.Contracts;

namespace SkillTech.Server.Modules.Reporting.API;

/// <summary>
/// Composition entry point for the Reporting module (read models, operational reports, exports).
/// </summary>
public sealed class ReportingModule : IModuleInstaller
{
    public void Install(IServiceCollection services, IConfiguration configuration)
    {
        // Register Reporting Application and Infrastructure services here.
    }
}
