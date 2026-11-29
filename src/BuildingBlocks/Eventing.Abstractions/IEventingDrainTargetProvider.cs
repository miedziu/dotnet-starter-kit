namespace FSH.Framework.Eventing.Abstractions;

/// <summary>
/// Enumerates the distinct databases holding outbox rows.
///
/// The framework default returns a single target (the configured connection).
/// </summary>
public interface IEventingDrainTargetProvider
{
    Task<IReadOnlyList<EventingDrainTarget>> GetTargetsAsync(CancellationToken ct = default);
}
