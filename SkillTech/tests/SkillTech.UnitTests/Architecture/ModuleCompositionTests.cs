using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SkillTech.Server.Extensions;
using SkillTech.Server.Modules.Identity.Application;
using SkillTech.Server.Shared.Clock;
using SkillTech.Server.Shared.Contracts;

namespace SkillTech.UnitTests.Architecture;

public class ModuleCompositionTests
{
    [Fact]
    public void AddSkillTechServices_ShouldRegisterSharedAndIdentityServices()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "SkillTech.Test",
                ["Jwt:Audience"] = "SkillTech.Client",
                ["Jwt:SigningKey"] = "TEST-SIGNING-KEY-AT-LEAST-32-CHARACTERS-LONG"
            })
            .Build();

        services.AddLogging();
        services.AddSkillTechServices(configuration);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var clock = scope.ServiceProvider.GetService<IClock>();
        Assert.NotNull(clock);
        Assert.IsType<SystemClock>(clock);

        Assert.NotNull(scope.ServiceProvider.GetService<IAuthService>());
        Assert.NotNull(scope.ServiceProvider.GetService<IUserManagementService>());
        Assert.NotNull(scope.ServiceProvider.GetService<ITokenService>());
        Assert.NotNull(scope.ServiceProvider.GetService<ICurrentUser>());
    }
}
