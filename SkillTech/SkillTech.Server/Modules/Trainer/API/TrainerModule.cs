using SkillTech.Server.Shared.Contracts;

namespace SkillTech.Server.Modules.Trainer.API;

/// <summary>
/// Composition entry point for the Trainer module (profiles, qualifications, skill mappings, availability).
/// </summary>
public sealed class TrainerModule : IModuleInstaller
{
    public void Install(IServiceCollection services, IConfiguration configuration)
    {
        // Register Trainer Application and Infrastructure services here.
    }
}
