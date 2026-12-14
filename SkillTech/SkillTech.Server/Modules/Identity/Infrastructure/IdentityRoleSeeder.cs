using Microsoft.AspNetCore.Identity;
using SkillTech.Server.Modules.Identity.Domain;

namespace SkillTech.Server.Modules.Identity.Infrastructure;

/// <summary>
/// Deterministically seeds platform roles (Admin, Trainer, Student, Support) on startup.
/// Does NOT hardcode or seed any administrator user or credentials.
/// </summary>
public sealed class IdentityRoleSeeder : IHostedService
{
    private static readonly SemaphoreSlim SeedLock = new(1, 1);

    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<IdentityRoleSeeder> _logger;

    public IdentityRoleSeeder(IServiceProvider serviceProvider, ILogger<IdentityRoleSeeder> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await SeedLock.WaitAsync(cancellationToken);
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();

            foreach (var roleName in RoleNames.All)
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    var result = await roleManager.CreateAsync(new ApplicationRole(roleName));
                    if (!result.Succeeded)
                    {
                        _logger.LogWarning("Failed to seed role {RoleName}.", roleName);
                    }
                }
            }
        }
        finally
        {
            SeedLock.Release();
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
