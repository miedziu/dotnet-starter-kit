using FSH.Framework.Core.Context;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Candidates;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Points;
using FSH.Modules.Civic.Features.v1.Profiles;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Candidates.WithdrawCandidateVote;

public sealed class WithdrawCandidateVoteCommandHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    ICivicProfileIntIdResolver profileResolver): ICommandHandler<WithdrawCandidateVoteCommand, MyPointsDto>
{
    public async ValueTask<MyPointsDto> Handle(
        WithdrawCandidateVoteCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        Guid userId = currentUser.GetUserId();
        int? userIntId = await profileResolver
            .ResolveAsync(userId, cancellationToken)
            .ConfigureAwait(false);

        ElectionDefinition? currentElection = CivicElections.CurrentAt(DateTimeOffset.UtcNow);
        if (userIntId is not null && currentElection is not null)
        {
            CandidateVote? existing = await dbContext.CandidateVotes
                .FirstOrDefaultAsync(
                    v => v.ElectionId == currentElection.Id && v.UserIntId == userIntId.Value,
                    cancellationToken)
                .ConfigureAwait(false);

            if (existing is not null)
            {
                VoteCooldown.EnsureCanChange(
                    existing.UpdatedAtUtc ?? existing.CreatedAtUtc,
                    DateTime.UtcNow);
                dbContext.CandidateVotes.Remove(existing);
                await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        return await CivicPointsCalculator
            .BuildMyPointsAsync(dbContext, profileResolver, userId, cancellationToken)
            .ConfigureAwait(false);
    }
}
