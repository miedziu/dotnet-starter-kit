using FSH.Framework.Core.Context;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Points;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Points.CastReferralValueVote;

public sealed class CastReferralValueVoteCommandHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser)
    : ICommandHandler<CastReferralValueVoteCommand, MyPointsDto>
{
    public async ValueTask<MyPointsDto> Handle(
        CastReferralValueVoteCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        Guid userId = currentUser.GetUserId();
        ReferralPointVote? existing = await dbContext.ReferralPointVotes
            .FirstOrDefaultAsync(v => v.UserId == userId, cancellationToken)
            .ConfigureAwait(false);

        if (existing is null)
        {
            dbContext.ReferralPointVotes.Add(ReferralPointVote.Cast(userId, command.Value));
        }
        else
        {
            existing.Change(command.Value);
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return await CivicPointsCalculator
            .BuildMyPointsAsync(dbContext, userId, cancellationToken)
            .ConfigureAwait(false);
    }
}
