using FSH.Framework.Core.Context;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Candidates;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Features.v1.Profiles;
using Mediator;

namespace FSH.Modules.Civic.Features.v1.Candidates.GetCandidateSentiment;

/// <summary>Aggregate sentiment counts plus the caller's own sentiment/note.</summary>
public sealed class GetCandidateSentimentQueryHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    ICivicProfileIntIdResolver profileResolver)
    : IQueryHandler<GetCandidateSentimentQuery, CandidateSentimentSummaryDto>
{
    public async ValueTask<CandidateSentimentSummaryDto> Handle(
        GetCandidateSentimentQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        _ = await CandidateSentimentSupport
            .LoadCandidateAsync(dbContext, query.CandidateId, tracked: false, cancellationToken)
            .ConfigureAwait(false);

        int? viewerIntId = currentUser.IsAuthenticated()
            ? await profileResolver.ResolveAsync(currentUser.GetUserId(), cancellationToken)
                .ConfigureAwait(false)
            : null;

        return await CandidateSentimentSupport
            .BuildSummaryAsync(dbContext, query.CandidateId, viewerIntId, cancellationToken)
            .ConfigureAwait(false);
    }
}
