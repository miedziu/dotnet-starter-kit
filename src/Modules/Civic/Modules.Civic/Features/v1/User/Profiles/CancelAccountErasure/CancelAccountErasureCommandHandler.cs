using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Profiles;
using FSH.Modules.Civic.Data;
using Mediator;
using System.Net;

namespace FSH.Modules.Civic.Features.v1.Profiles.CancelAccountErasure;

/// <summary>
/// Cancels a pending erasure during the grace period (ADR-0008). After the
/// grace period the request can no longer be cancelled — anonymisation is due.
/// A candidacy withdrawn at request time is not auto-reactivated.
/// </summary>
public sealed class CancelAccountErasureCommandHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    ICivicProfileIntIdResolver profileResolver)
    : ICommandHandler<CancelAccountErasureCommand, CivicProfileDto>
{
    public async ValueTask<CivicProfileDto> Handle(
        CancelAccountErasureCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var (userId, profile) = await MyProfileLoader.LoadTrackedAsync(currentUser, profileResolver, cancellationToken)
            .ConfigureAwait(false);

        if (profile.DeletionRequestedAtUtc is not null)
        {
            if (profile.ErasureDue(DateTime.UtcNow))
            {
                throw new CustomException(
                    "Okres karencji minął — usunięcie konta jest już w trakcie realizacji.",
                    (IEnumerable<string>?)null,
                    HttpStatusCode.BadRequest);
            }

            profile.CancelErasure(DateTime.UtcNow);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return CivicProfileMapper.ToDto(profile, userId);
    }
}
