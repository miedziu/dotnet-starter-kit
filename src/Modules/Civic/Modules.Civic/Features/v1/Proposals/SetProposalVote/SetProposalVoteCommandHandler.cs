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

public sealed class SetProposalVoteCommandHandler(CivicDbContext dbContext, ICurrentUser currentUser)
    : ICommandHandler<SetProposalVoteCommand, ProposalVoteResultDto>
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
                "Voting requires an authenticated user.",
                (IEnumerable<string>?)null,
                HttpStatusCode.Unauthorized);
        }

        var proposal = await dbContext.Proposals
            .FirstOrDefaultAsync(d => d.Id == command.ProposalId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Proposal {command.ProposalId} not found.");

        int userIntId = await CivicProfileIntIdResolver
            .ResolveRequiredAsync(dbContext, userId, cancellationToken)
            .ConfigureAwait(false);

        var existing = await dbContext.ProposalVotes
            .FirstOrDefaultAsync(
                v => v.ProposalId == command.ProposalId && v.UserIntId == userIntId,
                cancellationToken)
            .ConfigureAwait(false);

        if (command.Voted)
        {
            if (!proposal.IsOpen)
            {
                throw new CustomException(
                    "Voting on this proposal is closed.",
                    (IEnumerable<string>?)null,
                    HttpStatusCode.Conflict);
            }

            if (existing is null)
            {
                dbContext.ProposalVotes.Add(ProposalVote.Cast(command.ProposalId, userIntId));
                await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            }
        }
        else if (existing is not null)
        {
            dbContext.ProposalVotes.Remove(existing);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        int voteCount = await dbContext.ProposalVotes
            .CountAsync(v => v.ProposalId == command.ProposalId, cancellationToken)
            .ConfigureAwait(false);

        return new ProposalVoteResultDto(voteCount, command.Voted);
    }
}
