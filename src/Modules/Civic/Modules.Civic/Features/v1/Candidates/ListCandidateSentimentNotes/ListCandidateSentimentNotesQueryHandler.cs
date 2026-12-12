using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Candidates;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Candidates.ListCandidateSentimentNotes;

/// <summary>
/// Public anonymous sentiment notes: sentiment value + note text only — no
/// author, handle, avatar, or timestamp ever leaves this handler (ADR-0006).
/// </summary>
public sealed class ListCandidateSentimentNotesQueryHandler(
    CivicDbContext dbContext)
    : IQueryHandler<ListCandidateSentimentNotesQuery, IReadOnlyList<CandidateSentimentNoteDto>>
{
    public async ValueTask<IReadOnlyList<CandidateSentimentNoteDto>> Handle(
        ListCandidateSentimentNotesQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        _ = await CandidateSentimentSupport
            .LoadCandidateAsync(dbContext, query.CandidateId, tracked: false, cancellationToken)
            .ConfigureAwait(false);

        List<CandidateSentimentVote> rows = await dbContext.CandidateSentimentVotes
            .AsNoTracking()
            .Where(r => r.CandidateId == query.CandidateId
                && r.Sentiment != CandidateSentiment.None
                && r.Note != null)
            .OrderByDescending(r => r.UpdatedAtUtc ?? r.CreatedAtUtc)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return
        [
            .. rows.Select(r => new CandidateSentimentNoteDto(r.Sentiment.ToString(), r.Note!)),
        ];
    }
}
