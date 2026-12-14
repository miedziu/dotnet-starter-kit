using System.Net;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Candidates;

/// <summary>Shared helpers for Candidate sentiment votes (ADR-0006).</summary>
internal static class CandidateSentimentSupport
{
    public static CandidateSentiment ParseSentiment(string? value) =>
        value?.Trim().ToUpperInvariant() switch
        {
            "LIKE" or "POPIERAM" or "LUBIE" or "LUBIĘ" => CandidateSentiment.Like,
            "DISLIKE" or "NIEPOPIERAM" or "NIE POPIERAM" or "NIELUBIE" or "NIE LUBIĘ" => CandidateSentiment.Dislike,
            _ => throw new CustomException(
                "Sentiment musi być Like albo Dislike.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest),
        };

    public static async Task<Candidate> LoadCandidateAsync(
        CivicDbContext dbContext,
        Guid candidateId,
        bool tracked,
        CancellationToken cancellationToken)
    {
        IQueryable<Candidate> query = dbContext.Candidates;
        if (!tracked)
        {
            query = query.AsNoTracking();
        }

        return await query
            .FirstOrDefaultAsync(c => c.Id == candidateId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Nie znaleziono kandydata {candidateId}.");
    }

    /// <summary>Sentiment can be cast only on an active candidate of the current election.</summary>
    public static void EnsureCastable(Candidate candidate)
    {
        ArgumentNullException.ThrowIfNull(candidate);

        ElectionDefinition? current = CivicElections.CurrentAt(DateTimeOffset.UtcNow);
        if (!candidate.IsActive || current is null || candidate.ElectionId != current.Id)
        {
            throw new CustomException(
                "Sentiment możesz oddać tylko na aktywnego kandydata aktualnej kadencji.",
                (IEnumerable<string>?)null,
                HttpStatusCode.Conflict);
        }
    }

    public static async Task<CandidateSentimentSummaryDto> BuildSummaryAsync(
        CivicDbContext dbContext,
        Guid candidateId,
        int? viewerUserIntId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        List<CandidateSentimentVote> rows = await dbContext.CandidateSentimentVotes
            .AsNoTracking()
            .Where(r => r.CandidateId == candidateId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        CandidateSentimentVote? mine = viewerUserIntId is null
            ? null
            : rows.FirstOrDefault(r => r.UserIntId == viewerUserIntId.Value);

        return new CandidateSentimentSummaryDto(
            candidateId,
            rows.Count(r => r.Sentiment == CandidateSentiment.Like),
            rows.Count(r => r.Sentiment == CandidateSentiment.Dislike),
            mine?.Sentiment.ToString() ?? nameof(CandidateSentiment.None),
            mine?.Note);
    }

    public static AdminCandidateSentimentDto ToAdminDto(
        CandidateSentimentVote row,
        string? userName,
        string? displayName)
    {
        ArgumentNullException.ThrowIfNull(row);

        return new AdminCandidateSentimentDto(
            row.Id,
            row.CandidateId,
            userName,
            displayName,
            row.Sentiment.ToString(),
            row.Note,
            row.CreatedAtUtc,
            row.UpdatedAtUtc ?? row.CreatedAtUtc);
    }
}
