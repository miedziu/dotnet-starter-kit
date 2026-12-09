using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Points;
using FSH.Modules.Civic.Data;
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

        List<Guid> voterIds = await dbContext.RepresentativeVotes
            .AsNoTracking()
            .Where(v => v.RepresentativeId == query.RepresentativeId)
            .Select(v => v.UserId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        int value = await CivicPointsCalculator
            .GetReferralPointValueAsync(dbContext, cancellationToken)
            .ConfigureAwait(false);

        Dictionary<Guid, int> referralCounts = await dbContext.Referrals
            .AsNoTracking()
            .Where(r => voterIds.Contains(r.ReferrerUserId))
            .GroupBy(r => r.ReferrerUserId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserId, x => x.Count, cancellationToken)
            .ConfigureAwait(false);

        int totalPoints = referralCounts.Values.Sum(count => count * value);

        Guid currentUserId = currentUser.IsAuthenticated() ? currentUser.GetUserId() : Guid.Empty;
        int myContribution = voterIds.Contains(currentUserId) && referralCounts.TryGetValue(currentUserId, out int mine)
            ? mine * value
            : 0;

        return new RepresentativeSupportDto(
            query.RepresentativeId,
            fullName,
            voterIds.Count,
            totalPoints,
            myContribution);
    }
}
