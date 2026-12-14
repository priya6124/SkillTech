namespace SkillTech.Server.Shared.Clock;

/// <summary>
/// Abstraction over system time to keep domain and application logic deterministic and testable.
/// </summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

/// <summary>
/// Default system clock returning UTC time.
/// </summary>
public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
