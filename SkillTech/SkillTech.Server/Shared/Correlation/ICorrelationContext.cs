namespace SkillTech.Server.Shared.Correlation;

/// <summary>
/// Provides the correlation identifier for the current logical request or background operation.
/// </summary>
public interface ICorrelationContext
{
    string CorrelationId { get; }
}
