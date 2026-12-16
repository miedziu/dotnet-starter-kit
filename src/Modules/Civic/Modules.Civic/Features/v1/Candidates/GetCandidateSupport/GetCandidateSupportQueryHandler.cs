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
            ?? throw new NotFoundException($"Nie znaleziono kandydata {query.CandidateId}.");

        // Withdrawn candidates are retained but uncounted: report zeros while
        // their vote rows wait out the election. Active candidates of an ended
        // election keep their final tally for retrospection.
        if (!candidate.IsActive)
        {
            return new CandidateSupportDto(query.CandidateId, candidate.FullName, 0, 0, 0);
        }

        // Only the voter id and visibility are read below; projecting avoids
        // materializing full vote entities for every supporter.
        var voteRows = await dbContext.CandidateVotes
            .AsNoTracking()
            .Where(v => v.CandidateId == query.CandidateId)
            .OrderBy(v => v.CreatedAtUtc)
            .Select(v => new { v.UserIntId, v.IsPublic })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        List<int> voterIntIds = [.. voteRows.Select(v => v.UserIntId)];

        int value = await CivicPointsCalculator
            .GetReferralPointValueAsync(dbContext, cancellationToken)
            .ConfigureAwait(false);

        // EXISTS join instead of a voter-id IN list: the parameter list
        // would grow with every supporter and defeat index usage.
        Dictionary<int, int> referralCounts = await dbContext.Referrals
            .AsNoTracking()
            .Where(r => dbContext.CandidateVotes.Any(v =>
                v.CandidateId == query.CandidateId && v.UserIntId == r.ReferrerUserIntId))
            .GroupBy(r => r.ReferrerUserIntId)
            .Select(g => new { UserIntId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserIntId, x => x.Count, cancellationToken)
            .ConfigureAwait(false);

        int totalPoints = voterIntIds.Sum(
            voterIntId => CivicPointsCalculator.BasePoints +
                (referralCounts.GetValueOrDefault(voterIntId) * value));

        int myContribution = 0;
        bool myVoteIsPublic = false;
        if (currentUser.IsAuthenticated())
        {
            int? currentIntId = await profileResolver
                .ResolveAsync(currentUser.GetUserId(), cancellationToken)
                .ConfigureAwait(false);

            // One voter per candidate per election (PK), so indexing the
            // projected rows by user id is safe and avoids linear scans.
            Dictionary<int, bool> voteByUser = voteRows.ToDictionary(v => v.UserIntId, v => v.IsPublic);
            if (currentIntId is not null && voteByUser.TryGetValue(currentIntId.Value, out bool isPublic))
            {
                myContribution = CivicPointsCalculator.BasePoints +
                    (referralCounts.GetValueOrDefault(currentIntId.Value) * value);
                myVoteIsPublic = isPublic;
            }
        }

        var publicRows = voteRows.Where(v => v.IsPublic).ToList();
        Dictionary<int, string?> publicNames = publicRows.Count == 0
            ? []
            : (await dbContext.UserProfiles
                .AsNoTracking()
                .Where(p => dbContext.CandidateVotes.Any(v =>
                    v.CandidateId == query.CandidateId && v.IsPublic && v.UserIntId == p.Id))
                .Select(p => new { p.Id, p.UserName })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false))
              .ToDictionary(
                    x => x.Id,
                    x => x.UserName);

        List<CandidatePublicVoterDto> publicVoters =
        [
            .. publicRows.Select(v => new CandidatePublicVoterDto(
                publicNames.GetValueOrDefault(v.UserIntId),
                CivicPointsCalculator.BasePoints + (referralCounts.GetValueOrDefault(v.UserIntId) * value))),
        ];

        return new CandidateSupportDto(
            query.CandidateId,
            candidate.FullName,
            voterIntIds.Count,
            totalPoints,
            myContribution,
            publicVoters,
            myVoteIsPublic);
    }
}
