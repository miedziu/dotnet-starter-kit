using System.Net;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Candidates;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Profiles;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Candidates.CastCandidateSentiment;

/// <summary>
/// Records the caller's informational Like/Dislike on a candidate (ADR-0006).
/// Global by design — unlike CandidateVote there is no district restriction —
/// and private: the voter's identity is never exposed by sentiment reads.
/// Changes to an existing sentiment respect the 30s vote-change cooldown.
/// </summary>
public sealed class CastCandidateSentimentCommandHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    ICivicProfileIntIdResolver profileResolver)
    : ICommandHandler<CastCandidateSentimentCommand, CandidateSentimentSummaryDto>
{
    public async ValueTask<CandidateSentimentSummaryDto> Handle(
        CastCandidateSentimentCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        Guid userId = currentUser.GetUserId();
        CivicUserProfile profile = await profileResolver
            .LoadTrackedProfileAsync(userId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new CustomException(
                "Complete registration before continuing.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);

        if (!profile.IsRegistrationComplete)
        {
            throw new CustomException(
                "Complete registration before continuing.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);
        }

        Candidate candidate = await CandidateSentimentSupport
            .LoadCandidateAsync(dbContext, command.CandidateId, tracked: false, cancellationToken)
            .ConfigureAwait(false);
        CandidateSentimentSupport.EnsureCastable(candidate);

        CandidateSentiment sentiment = CandidateSentimentSupport.ParseSentiment(command.Sentiment);
        string? note = CandidateSentimentVote.NormalizeNote(sentiment, command.Note);

        CandidateSentimentVote? existing = await dbContext.CandidateSentimentVotes
            .FirstOrDefaultAsync(
                r => r.CandidateId == command.CandidateId && r.UserIntId == profile.Id,
                cancellationToken)
            .ConfigureAwait(false);

        if (existing is null)
        {
            dbContext.CandidateSentimentVotes.Add(
                CandidateSentimentVote.Cast(command.CandidateId, profile.Id, sentiment, note));
        }
        else if (existing.Sentiment != sentiment
            || !string.Equals(existing.Note, note, StringComparison.Ordinal))
        {
            VoteCooldown.EnsureCanChange(
                existing.UpdatedAtUtc ?? existing.CreatedAtUtc,
                DateTime.UtcNow);
            existing.Record(sentiment, note);
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return await CandidateSentimentSupport
            .BuildSummaryAsync(dbContext, command.CandidateId, profile.Id, cancellationToken)
            .ConfigureAwait(false);
    }
}
