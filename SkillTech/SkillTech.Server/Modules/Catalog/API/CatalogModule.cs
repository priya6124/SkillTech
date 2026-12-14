using SkillTech.Server.Shared.Contracts;

namespace SkillTech.Server.Modules.Catalog.API;

/// <summary>
/// Composition entry point for the Catalog module (SkillCategories, Skills, CourseDefinitions, CourseMedia).
/// </summary>
public sealed class CatalogModule : IModuleInstaller
{
    public void Install(IServiceCollection services, IConfiguration configuration)
    {
        // Register Catalog Application and Infrastructure services here.
    }
}
