
using SkillTech.Server.Modules.Billing.API;
using SkillTech.Server.Modules.Booking.API;
using SkillTech.Server.Modules.Catalog.API;
using SkillTech.Server.Modules.Communication.API;
using SkillTech.Server.Modules.Identity.API;
using SkillTech.Server.Modules.Location.API;
using SkillTech.Server.Modules.Payments.API;
using SkillTech.Server.Modules.Reporting.API;
using SkillTech.Server.Modules.Scheduling.API;
using SkillTech.Server.Modules.Student.API;
using SkillTech.Server.Modules.Trainer.API;
using SkillTech.Server.Shared.Clock;
using SkillTech.Server.Shared.Contracts;
using Microsoft.OpenApi;

namespace SkillTech.Server.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSkillTechServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSharedBuildingBlocks();
        services.AddSkillTechModules(configuration);
        return services;
    }

    // Swagger service registration
    public static IServiceCollection AddSwaggerDocumentation(
        this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();

        services.AddSwaggerGen(options =>
        {
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Enter your JWT token"
            });

            options.AddSecurityRequirement(document =>
                new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                });
        });

        return services;
    }

    private static IServiceCollection AddSharedBuildingBlocks(
        this IServiceCollection services)
    {
        services.AddSingleton<IClock, SystemClock>();
        return services;
    }

    private static IServiceCollection AddSkillTechModules(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        IModuleInstaller[] installers =
        [
            new IdentityModule(),
            new CatalogModule(),
            new TrainerModule(),
            new StudentModule(),
            new LocationModule(),
            new SchedulingModule(),
            new BookingModule(),
            new PaymentsModule(),
            new BillingModule(),
            new CommunicationModule(),
            new ReportingModule()
        ];

        foreach (var installer in installers)
        {
            installer.Install(services, configuration);
        }

        return services;
    }
}
