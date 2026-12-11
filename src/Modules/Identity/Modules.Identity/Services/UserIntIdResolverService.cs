using FSH.Framework.Core.Exceptions;
using FSH.Modules.Identity.Contracts.Services;
using FSH.Modules.Identity.Data;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Identity.Services;

internal sealed class UserIntIdResolverService(
    IdentityDbContext db) : IUserIntIdResolver
{
    public async Task<int> GetIntIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        int? intId = await db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => (int?)u.IntId)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return intId ?? throw new NotFoundException($"User with Id '{userId}' not found.");
    }

    public async Task<Guid> GetGuidAsync(int intId, CancellationToken cancellationToken = default)
    {
        string? userId = await db.Users
            .AsNoTracking()
            .Where(u => u.IntId == intId)
            .Select(u => u.Id)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (string.IsNullOrEmpty(userId))
        {
            throw new NotFoundException($"User with IntId '{intId}' not found.");
        }

        return Guid.Parse(userId);
    }
}
