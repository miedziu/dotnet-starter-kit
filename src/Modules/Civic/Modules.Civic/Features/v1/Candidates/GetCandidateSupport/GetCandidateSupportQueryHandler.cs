using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Candidates;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Points;
using FSH.Modules.Civic.Features.v1.Profiles;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Candidates.GetCandidateSupport;

public sealed class GetCandidateSupportQueryHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    ICivicProfileIntIdResolver profileResolver): IQueryHandler<GetCandidateSupportQuery, CandidateSupportDto>
{
    public async ValueTask<CandidateSupportDto> Handle(
        GetCandidateSupportQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        Candidate candidate = await dbContext.Candidates
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == query.CandidateId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Candidate {query.CandidateId} was not found.");

        // Withdrawn candidates are retained but uncounted: report zeros while
        // their vote rows wait out the election. Active candidates of an ended
        // election keep their final tally for retrospection.
        if (!candidate.IsActive)
        {
            return new CandidateSupportDto(query.CandidateId, candidate.FullName, 0, 0, 0);
        }

        List<int> voterIntIds = await dbContext.CandidateVotes
            .AsNoTracking()
            .Where(v => v.CandidateId == query.CandidateId)
            .Select(v => v.UserIntId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        int value = await CivicPointsCalculator
            .GetReferralPointValueAsync(dbContext, cancellationToken)
            .ConfigureAwait(false);

        Dictionary<int, int> referralCounts = await dbContext.Referrals
            .AsNoTracking()
            .Where(r => voterIntIds.Contains(r.ReferrerUserIntId))
            .GroupBy(r => r.ReferrerUserIntId)
            .Select(g => new { UserIntId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserIntId, x => x.Count, cancellationToken)
            .ConfigureAwait(false);

        int totalPoints = voterIntIds.Sum(
            voterIntId => CivicPointsCalculator.BasePoints +
                (referralCounts.GetValueOrDefault(voterIntId) * value));

        int myContribution = 0;
        if (currentUser.IsAuthenticated())
        {
            int? currentIntId = await profileResolver
                .ResolveAsync(currentUser.GetUserId(), cancellationToken)
                .ConfigureAwait(false);

            if (currentIntId is not null && voterIntIds.Contains(currentIntId.Value))
            {
                myContribution = CivicPointsCalculator.BasePoints +
                    (referralCounts.GetValueOrDefault(currentIntId.Value) * value);
            }
        }

        return new CandidateSupportDto(
            query.CandidateId,
            candidate.FullName,
            voterIntIds.Count,
            totalPoints,
            myContribution);
    }
}
