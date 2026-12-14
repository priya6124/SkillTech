namespace SkillTech.Server.Shared.Outbox;

/// <summary>
/// Marker contract for a serialized integration event stored in a module's transactional outbox.
/// </summary>
public interface IOutboxMessage
{
    Guid Id { get; }
    string EventType { get; }
    string PayloadJson { get; }
    DateTimeOffset OccurredAtUtc { get; }
    DateTimeOffset? ProcessedAtUtc { get; }
}

/// <summary>
/// Enqueues integration events within the current module transaction for reliable async publishing.
/// </summary>
public interface IOutboxWriter
{
    Task EnqueueAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken = default)
        where TEvent : class;
}
