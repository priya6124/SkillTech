using SkillTech.Server.Shared.Contracts;

namespace SkillTech.Server.Modules.Payments.API;

/// <summary>
/// Composition entry point for the Payments module (payment orders, transactions, webhook inbox, refunds).
/// </summary>
public sealed class PaymentsModule : IModuleInstaller
{
    public void Install(IServiceCollection services, IConfiguration configuration)
    {
        // Register Payments Application and Infrastructure services here.
    }
}
