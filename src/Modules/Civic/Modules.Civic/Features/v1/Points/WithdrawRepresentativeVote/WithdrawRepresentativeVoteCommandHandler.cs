using FSH.Framework.Core.Context;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Points;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Profiles;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Points.WithdrawRepresentativeVote;

public sealed class WithdrawRepresentativeVoteCommandHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser)
    : ICommandHandler<WithdrawRepresentativeVoteCommand, MyPointsDto>
{
    public async ValueTask<MyPointsDto> Handle(
        WithdrawRepresentativeVoteCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        Guid userId = currentUser.GetUserId();
        int? userIntId = await CivicProfileIntIdResolver
            .ResolveAsync(dbContext, userId, cancellationToken)
            .ConfigureAwait(false);

        if (userIntId is not null)
        {
            RepresentativeVote? existing = await dbContext.RepresentativeVotes
                .FirstOrDefaultAsync(v => v.UserIntId == userIntId.Value, cancellationToken)
                .ConfigureAwait(false);

            if (existing is not null)
            {
                dbContext.RepresentativeVotes.Remove(existing);
                await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        return await CivicPointsCalculator
            .BuildMyPointsAsync(dbContext, userId, cancellationToken)
            .ConfigureAwait(false);
    }
}
