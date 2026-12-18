namespace SkillTech.Server.Shared.Contracts;

/// <summary>
/// Marker interface for cross-module integration events published via the outbox.
/// </summary>
public interface IIntegrationEvent
{
    Guid EventId { get; }
    DateTimeOffset OccurredAtUtc { get; }
}

/// <summary>
/// Contract for a module to register its services into the host DI container.
/// </summary>
public interface IModuleInstaller
{
    void Install(IServiceCollection services, IConfiguration configuration);
}

/// <summary>
/// Represents the authenticated actor for the current request without coupling modules to Identity internals.
/// </summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    string? UserId { get; }
    IReadOnlyCollection<string> Roles { get; }
}
