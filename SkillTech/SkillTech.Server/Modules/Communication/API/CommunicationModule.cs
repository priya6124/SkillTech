using SkillTech.Server.Shared.Contracts;

namespace SkillTech.Server.Modules.Communication.API;

/// <summary>
/// Composition entry point for the Communication module (conversations, messages, SignalR hubs, notifications).
/// </summary>
public sealed class CommunicationModule : IModuleInstaller
{
    public void Install(IServiceCollection services, IConfiguration configuration)
    {
        // Register Communication Application and Infrastructure services here.
    }
}
