using System.Net;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Proposals;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Profiles;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Proposals.SetProposalVote;

public sealed class SetProposalVoteCommandHandler(CivicDbContext dbContext, ICurrentUser currentUser, ICivicProfileIntIdResolver profileResolver): ICommandHandler<SetProposalVoteCommand, ProposalVoteResultDto>
{
    public async ValueTask<ProposalVoteResultDto> Handle(
        SetProposalVoteCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        Guid userId = currentUser.GetUserId();
        if (userId == Guid.Empty)
        {
            throw new CustomException(
                "Głosowanie wymaga zalogowanego konta.",
                (IEnumerable<string>?)null,
                HttpStatusCode.Unauthorized);
        }

        Proposal proposal = await dbContext.Proposals
            .FirstOrDefaultAsync(d => d.Id == command.ProposalId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Nie znaleziono propozycji {command.ProposalId}.");

        if (!proposal.IsPublished)
        {
            throw new CustomException(
                "Ta propozycja nie została jeszcze opublikowana.",
                (IEnumerable<string>?)null,
                HttpStatusCode.Conflict);
        }

        CivicUserProfile profile = await profileResolver
            .LoadTrackedProfileAsync(userId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new CustomException(
                "Dokończ rejestrację, aby kontynuować.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);

        if (!profile.IsRegistrationComplete)
        {
            throw new CustomException(
                "Dokończ rejestrację, aby kontynuować.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);
        }

        if (!ProposalScope.Includes(proposal, profile))
        {
            throw new ForbiddenException("Możesz głosować wyłącznie na propozycje z własnego obszaru terytorialnego.");
        }

        int userIntId = profile.Id;
        ProposalVote? existing = await dbContext.ProposalVotes
            .FirstOrDefaultAsync(
                v => v.ProposalId == command.ProposalId && v.UserIntId == userIntId,
                cancellationToken)
            .ConfigureAwait(false);

        DateTime now = DateTime.UtcNow;
        bool resultIsPublic = false;

        if (command.Voted)
        {
            if (!proposal.IsOpenAt(now))
            {
                throw new CustomException(
                    "Głosowanie nad tą propozycją zostało zamknięte.",
                    (IEnumerable<string>?)null,
                    HttpStatusCode.Conflict);
            }

            if (existing is null)
            {
                resultIsPublic = command.IsPublic ?? profile.ProposalVotesPublicByDefault;
                dbContext.ProposalVotes.Add(ProposalVote.Cast(command.ProposalId, userIntId, resultIsPublic));
                await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            }
            else
            {
                resultIsPublic = command.IsPublic ?? existing.IsPublic;
                if (resultIsPublic != existing.IsPublic)
                {
                    VoteCooldown.EnsureCanChange(existing.UpdatedAtUtc ?? existing.CreatedAtUtc, now);
                    existing.SetPublic(resultIsPublic);
                    await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                }
            }
        }
        else if (existing is not null)
        {
            VoteCooldown.EnsureCanChange(existing.UpdatedAtUtc ?? existing.CreatedAtUtc, now);
            dbContext.ProposalVotes.Remove(existing);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        int voteCount = await dbContext.ProposalVotes
            .CountAsync(v => v.ProposalId == command.ProposalId, cancellationToken)
            .ConfigureAwait(false);

        return new ProposalVoteResultDto(voteCount, command.Voted, resultIsPublic);
    }
}
