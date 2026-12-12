using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Candidates;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Candidates.ListAdminCandidateSentiment;

/// <summary>
/// Admin-only attributed sentiment rows (endpoint gated by
/// Users.ManageReputation). This is the sole read path that joins authors.
/// </summary>
public sealed class ListAdminCandidateSentimentQueryHandler(
    CivicDbContext dbContext)
    : IQueryHandler<ListAdminCandidateSentimentQuery, IReadOnlyList<AdminCandidateSentimentDto>>
{
    public async ValueTask<IReadOnlyList<AdminCandidateSentimentDto>> Handle(
        ListAdminCandidateSentimentQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        _ = await CandidateSentimentSupport
            .LoadCandidateAsync(dbContext, query.CandidateId, tracked: false, cancellationToken)
            .ConfigureAwait(false);

        List<CandidateSentimentVote> rows = await dbContext.CandidateSentimentVotes
            .AsNoTracking()
            .Where(r => r.CandidateId == query.CandidateId
                && (r.Sentiment != CandidateSentiment.None || r.Note != null))
            .OrderByDescending(r => r.UpdatedAtUtc ?? r.CreatedAtUtc)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        if (rows.Count == 0)
        {
            return [];
        }

        Dictionary<int, (string? UserName, string? DisplayName)> authors = await dbContext.UserProfiles
            .AsNoTracking()
            .Where(p => rows.Select(r => r.UserIntId).Contains(p.Id))
            .Select(p => new { p.Id, p.UserName, p.DisplayName })
            .ToDictionaryAsync(x => x.Id, x => (x.UserName, x.DisplayName), cancellationToken)
            .ConfigureAwait(false);

        return
        [
            .. rows.Select(r =>
            {
                authors.TryGetValue(r.UserIntId, out var author);
                return CandidateSentimentSupport.ToAdminDto(r, author.UserName, author.DisplayName);
            }),
        ];
    }
}
