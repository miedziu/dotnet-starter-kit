namespace FSH.Modules.Identity.Contracts.Services;

/// <summary>
/// Resolves between the external string user id (JWT subject, DTOs) and the
/// internal integer surrogate id (<c>FshUser.IntId</c>) that other modules use
/// for internal references. The int id is server-internal only: it is never
/// emitted in tokens, DTOs or routes.
/// </summary>
public interface IUserIntIdResolver
{
    /// <summary>
    /// Gets the internal integer id for a user by their external string id.
    /// Throws NotFoundException if the user is not found.
    /// </summary>
    Task<int> GetIntIdAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the external Guid id for a user by their internal integer id.
    /// Throws NotFoundException if the user is not found.
    /// </summary>
    Task<Guid> GetGuidAsync(int intId, CancellationToken cancellationToken = default);
}
