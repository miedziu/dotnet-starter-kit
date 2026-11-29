namespace FSH.Framework.Eventing.Abstractions;

/// <summary>
/// Installs the ambient tenant context — including the dedicated connection string — for the
/// duration of one drain pass, so an <c>EventingDbContext</c> resolved inside that scope targets
/// the right database.
/// </summary>
public interface IEventingDrainScope
{
    IDisposable Begin(EventingDrainTarget target);
}
