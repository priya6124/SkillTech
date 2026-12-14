using SkillTech.Server.Shared.Contracts;

namespace SkillTech.Server.Modules.Billing.API;

/// <summary>
/// Composition entry point for the Billing module (invoices, invoice lines, credit notes, coupons).
/// </summary>
public sealed class BillingModule : IModuleInstaller
{
    public void Install(IServiceCollection services, IConfiguration configuration)
    {
        // Register Billing Application and Infrastructure services here.
    }
}
