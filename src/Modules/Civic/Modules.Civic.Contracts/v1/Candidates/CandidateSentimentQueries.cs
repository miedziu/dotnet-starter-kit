using FSH.Modules.Civic.Contracts.Dtos;
using Mediator;

namespace FSH.Modules.Civic.Contracts.v1.Candidates;

/// <summary>Aggregate sentiment counts plus the caller's own sentiment/note. Public read.</summary>
public sealed record GetCandidateSentimentQuery(Guid CandidateId)
    : IQuery<CandidateSentimentSummaryDto>;

/// <summary>
/// Record (or change) the caller's informational sentiment on a candidate.
/// Sentiment is "Like" or "Dislike"; the note is optional for both.
/// </summary>
public sealed record CastCandidateSentimentCommand(
    Guid CandidateId,
    string Sentiment,
    string? Note = null) : ICommand<CandidateSentimentSummaryDto>;

/// <summary>Withdraw the caller's sentiment (row retained as None for the cooldown).</summary>
public sealed record WithdrawCandidateSentimentCommand(Guid CandidateId)
    : ICommand<CandidateSentimentSummaryDto>;

/// <summary>Public anonymous sentiment notes for a candidate (value + note only, ADR-0006).</summary>
public sealed record ListCandidateSentimentNotesQuery(Guid CandidateId)
    : IQuery<IReadOnlyList<CandidateSentimentNoteDto>>;

/// <summary>Admin-only attributed sentiment rows for moderation (Users.ManageReputation).</summary>
public sealed record ListAdminCandidateSentimentQuery(Guid CandidateId)
    : IQuery<IReadOnlyList<AdminCandidateSentimentDto>>;

/// <summary>Admin-only: replace a sentiment note's text (redaction). No reputation penalty.</summary>
public sealed record UpdateAdminCandidateSentimentNoteCommand(
    Guid SentimentId,
    string? Note) : ICommand<AdminCandidateSentimentDto>;

/// <summary>Admin-only: clear a sentiment note for abuse. Charges the author −5 once per row.</summary>
public sealed record DeleteAdminCandidateSentimentNoteCommand(Guid SentimentId)
    : ICommand<Guid>;

/// <summary>Admin-only: delete a whole sentiment vote for abuse. Charges the author −5 once per row.</summary>
public sealed record DeleteAdminCandidateSentimentCommand(Guid SentimentId)
    : ICommand<Guid>;
