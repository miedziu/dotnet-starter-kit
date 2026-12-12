using FSH.Framework.Core.Context;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Candidates;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Profiles;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Candidates.WithdrawCandidateSentiment;

/// <summary>
/// Withdraws the caller's sentiment by recording None (row retained so the
/// 30s change cooldown keeps anchoring). Idempotent.
/// </summary>
public sealed class WithdrawCandidateSentimentCommandHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    ICivicProfileIntIdResolver profileResolver)
    : ICommandHandler<WithdrawCandidateSentimentCommand, CandidateSentimentSummaryDto>
{
    public async ValueTask<CandidateSentimentSummaryDto> Handle(
        WithdrawCandidateSentimentCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        Guid userId = currentUser.GetUserId();
        int? userIntId = await profileResolver
            .ResolveAsync(userId, cancellationToken)
            .ConfigureAwait(false);

        if (userIntId is not null)
        {
            CandidateSentimentVote? existing = await dbContext.CandidateSentimentVotes
                .FirstOrDefaultAsync(
                    r => r.CandidateId == command.CandidateId && r.UserIntId == userIntId.Value,
                    cancellationToken)
                .ConfigureAwait(false);

            if (existing is not null && existing.Sentiment != CandidateSentiment.None)
            {
                VoteCooldown.EnsureCanChange(
                    existing.UpdatedAtUtc ?? existing.CreatedAtUtc,
                    DateTime.UtcNow);
                existing.Record(CandidateSentiment.None, null);
                await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        return await CandidateSentimentSupport
            .BuildSummaryAsync(dbContext, command.CandidateId, userIntId, cancellationToken)
            .ConfigureAwait(false);
    }
}
