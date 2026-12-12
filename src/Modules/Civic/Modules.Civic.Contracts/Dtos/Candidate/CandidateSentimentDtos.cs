namespace FSH.Modules.Civic.Contracts.Dtos;

/// <summary>
/// Aggregate sentiment state for one candidate. The caller's own sentiment and
/// note are included when signed in; nobody else's identity ever appears here.
/// </summary>
/// <param name="CandidateId">Candidate identifier.</param>
/// <param name="LikeCount">Number of Like sentiment votes.</param>
/// <param name="DislikeCount">Number of Dislike sentiment votes.</param>
/// <param name="MySentiment">Caller's sentiment: Like | Dislike | None.</param>
/// <param name="MyNote">Caller's own note, when present.</param>
public sealed record CandidateSentimentSummaryDto(
    Guid CandidateId,
    int LikeCount,
    int DislikeCount,
    string MySentiment,
    string? MyNote);

/// <summary>
/// One public sentiment note. Deliberately carries no author, handle, avatar,
/// or timestamp — only the sentiment value and the note text (ADR-0006).
/// </summary>
/// <param name="Sentiment">Like | Dislike.</param>
/// <param name="Note">Note text (never empty on listed rows).</param>
public sealed record CandidateSentimentNoteDto(string Sentiment, string Note);

/// <summary>
/// Admin-only attributed sentiment row for moderation. Author identity is
/// visible only on this DTO, behind the Users.ManageReputation permission.
/// </summary>
public sealed record AdminCandidateSentimentDto(
    Guid Id,
    Guid CandidateId,
    string? UserName,
    string? DisplayName,
    string Sentiment,
    string? Note,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
