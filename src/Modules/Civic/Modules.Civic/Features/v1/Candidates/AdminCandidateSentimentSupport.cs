using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Candidates;

/// <summary>Shared Admin sentiment moderation helpers (ADR-0006).</summary>
internal static class AdminCandidateSentimentSupport
{
    public const int AbusePenalty = -5;

    public static async Task<CandidateSentimentVote> LoadRowAsync(
        CivicDbContext dbContext,
        Guid sentimentId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        return await dbContext.CandidateSentimentVotes
            .FirstOrDefaultAsync(r => r.Id == sentimentId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Nie znaleziono sentymentu kandydata {sentimentId}.");
    }

    /// <summary>Charges the one-off −5 abuse penalty when the row still owes it.</summary>
    public static async Task ApplyPenaltyOnceAsync(
        CivicDbContext dbContext,
        CandidateSentimentVote row,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(row);

        if (!row.TryMarkModerationPenaltyApplied())
        {
            return;
        }

        CivicUserProfile? author = await dbContext.UserProfiles
            .FirstOrDefaultAsync(p => p.Id == row.UserIntId, cancellationToken)
            .ConfigureAwait(false);
        author?.AdjustReputation(AbusePenalty);
    }

    public static async Task<AdminCandidateSentimentDto> ToDtoAsync(
        CivicDbContext dbContext,
        CandidateSentimentVote row,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(row);

        var author = await dbContext.UserProfiles
            .AsNoTracking()
            .Where(p => p.Id == row.UserIntId)
            .Select(p => new { p.UserName, p.DisplayName })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return CandidateSentimentSupport.ToAdminDto(row, author?.UserName, author?.DisplayName);
    }
}
