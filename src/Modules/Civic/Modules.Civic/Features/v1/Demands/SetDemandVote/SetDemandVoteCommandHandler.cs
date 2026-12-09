using System.Net;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Demands;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Demands.SetDemandVote;

public sealed class SetDemandVoteCommandHandler(CivicDbContext dbContext, ICurrentUser currentUser)
    : ICommandHandler<SetDemandVoteCommand, DemandVoteResultDto>
{
    public async ValueTask<DemandVoteResultDto> Handle(
        SetDemandVoteCommand command,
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

        var demand = await dbContext.Demands
            .FirstOrDefaultAsync(d => d.Id == command.DemandId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Demand {command.DemandId} not found.");

        var existing = await dbContext.DemandVotes
            .FirstOrDefaultAsync(
                v => v.DemandId == command.DemandId && v.UserId == userId,
                cancellationToken)
            .ConfigureAwait(false);

        if (command.Voted)
        {
            if (!demand.IsOpen)
            {
                throw new CustomException(
                    "Voting on this demand is closed.",
                    (IEnumerable<string>?)null,
                    HttpStatusCode.Conflict);
            }

            if (existing is null)
            {
                dbContext.DemandVotes.Add(DemandVote.Cast(command.DemandId, userId));
                await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            }
        }
        else if (existing is not null)
        {
            dbContext.DemandVotes.Remove(existing);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        int voteCount = await dbContext.DemandVotes
            .CountAsync(v => v.DemandId == command.DemandId, cancellationToken)
            .ConfigureAwait(false);

        return new DemandVoteResultDto(voteCount, command.Voted);
    }
}
