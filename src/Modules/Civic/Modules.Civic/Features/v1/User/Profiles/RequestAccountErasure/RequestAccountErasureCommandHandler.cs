using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Profiles;
using FSH.Modules.Civic.Data;
using FSH.Modules.Identity.Contracts.Services;
using Mediator;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace FSH.Modules.Civic.Features.v1.Profiles.RequestAccountErasure;

/// <summary>
/// Starts the erasure grace period (ADR-0008): password step-up, profile
/// marked pending, own candidacies withdrawn (hidden). The account itself
/// stays active during grace so the user can cancel; completion (anonymisation
/// onto a tombstone) happens in <c>AccountErasureJob</c> after 30 days.
/// </summary>
public sealed class RequestAccountErasureCommandHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    ICivicProfileIntIdResolver profileResolver,
    IUserPasswordService passwordService)
    : ICommandHandler<RequestAccountErasureCommand, CivicProfileDto>
{
    public async ValueTask<CivicProfileDto> Handle(
        RequestAccountErasureCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var (userId, profile) = await MyProfileLoader.LoadTrackedAsync(currentUser, profileResolver, cancellationToken)
            .ConfigureAwait(false);

        if (!profile.IsRegistrationComplete)
        {
            throw new CustomException(
                "Aby usunąć konto, najpierw dokończ rejestrację.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);
        }

        await MyProfileLoader.VerifyPasswordAsync(passwordService, userId, command.Password, cancellationToken)
            .ConfigureAwait(false);

        if (profile.DeletionRequestedAtUtc is null)
        {
            profile.RequestErasure(DateTime.UtcNow);

            var candidacies = await dbContext.Candidates
                .Where(c => c.UserIntId == profile.Id && c.IsActive)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);
            foreach (var candidacy in candidacies)
            {
                candidacy.Withdraw();
            }

            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return CivicProfileMapper.ToDto(profile, userId);
    }
}
