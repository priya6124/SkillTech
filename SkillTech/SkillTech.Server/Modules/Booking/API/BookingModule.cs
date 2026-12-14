using SkillTech.Server.Shared.Contracts;

namespace SkillTech.Server.Modules.Booking.API;

/// <summary>
/// Composition entry point for the Booking module (reservation holds, enrollments, status history).
/// </summary>
public sealed class BookingModule : IModuleInstaller
{
    public void Install(IServiceCollection services, IConfiguration configuration)
    {
        // Register Booking Application and Infrastructure services here.
    }
}
