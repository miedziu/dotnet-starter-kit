using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Points;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Features.v1.Profiles;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Points.GetRepresentativeSupport;

public sealed class GetRepresentativeSupportQueryHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser)
    : IQueryHandler<GetRepresentativeSupportQuery, RepresentativeSupportDto>
{
    public async ValueTask<RepresentativeSupportDto> Handle(
        GetRepresentativeSupportQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        string fullName = await dbContext.Representatives
            .AsNoTracking()
            .Where(r => r.Id == query.RepresentativeId)
            .Select(r => r.FullName)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Representative {query.RepresentativeId} was not found.");

        List<int> voterIntIds = await dbContext.RepresentativeVotes
            .AsNoTracking()
            .Where(v => v.RepresentativeId == query.RepresentativeId)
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

        int totalPoints = referralCounts.Values.Sum(count => count * value);

        int myContribution = 0;
        if (currentUser.IsAuthenticated())
        {
            int? currentIntId = await CivicProfileIntIdResolver
                .ResolveAsync(dbContext, currentUser.GetUserId(), cancellationToken)
                .ConfigureAwait(false);

            if (currentIntId is not null
                && voterIntIds.Contains(currentIntId.Value)
                && referralCounts.TryGetValue(currentIntId.Value, out int mine))
            {
                myContribution = mine * value;
            }
        }

        return new RepresentativeSupportDto(
            query.RepresentativeId,
            fullName,
            voterIntIds.Count,
            totalPoints,
            myContribution);
    }
}
