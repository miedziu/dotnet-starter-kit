namespace FSH.Modules.Civic.Contracts.Dtos;

/// <summary>
/// Public view of a Registered user's civic profile, keyed by the public
/// <see cref="UserName"/> handle. Private data never leaves the server:
/// private votes appear only as counts, and candidate sentiment (always
/// anonymous, ADR-0006) only as Like/Dislike totals.
/// </summary>
/// <param name="UserName">Public handle chosen at registration.</param>
/// <param name="DisplayName">Display name shown on public vote lists.</param>
/// <param name="CreatedAtUtc">When registration step 1 created the profile.</param>
/// <param name="RegistrationCompletedAtUtc">When registration completed (null until then).</param>
/// <param name="Reputation">Stored standing score in [-128, 127].</param>
/// <param name="IsModerator">Whether reputation is at or above the moderator threshold.</param>
/// <param name="VoivodeshipName">Registered voivodeship name, when set.</param>
/// <param name="DistrictName">Registered powiat name, when set.</param>
/// <param name="CommuneName">Registered commune name, when set.</param>
/// <param name="ElectoralDistrictName">Derived electoral district name, when set.</param>
/// <param name="ElectoralDistrictCode">Derived electoral district code (e.g. PL-07), when set.</param>
/// <param name="CandidateId">Id of the user's active candidate profile, when one exists.</param>
/// <param name="CandidateName">Full name on that candidate profile, when present.</param>
/// <param name="ProposalVotesTotal">All proposal votes cast (public + private).</param>
/// <param name="ProposalVotesPublic">Proposal votes attributed publicly.</param>
/// <param name="ProposalVotesPrivate">Proposal votes kept private (count only).</param>
/// <param name="CandidateVotesTotal">All candidate votes cast across elections.</param>
/// <param name="CandidateVotesPublic">Candidate votes attributed publicly.</param>
/// <param name="CandidateVotesPrivate">Candidate votes kept private (count only).</param>
/// <param name="SentimentLikes">Total informational Like sentiments cast (targets never disclosed).</param>
/// <param name="SentimentDislikes">Total informational Dislike sentiments cast (targets never disclosed).</param>
/// <param name="ProposalVotes">Publicly attributed proposal votes, newest first.</param>
/// <param name="CandidateVotes">Publicly attributed candidate votes, newest first.</param>
public sealed record PublicUserProfileDto(
    string UserName,
    string? DisplayName,
    DateTime CreatedAtUtc,
    DateTime? RegistrationCompletedAtUtc,
    sbyte Reputation,
    bool IsModerator,
    string? VoivodeshipName,
    string? DistrictName,
    string? CommuneName,
    string? ElectoralDistrictName,
    string? ElectoralDistrictCode,
    Guid? CandidateId,
    string? CandidateName,
    int ProposalVotesTotal,
    int ProposalVotesPublic,
    int ProposalVotesPrivate,
    int CandidateVotesTotal,
    int CandidateVotesPublic,
    int CandidateVotesPrivate,
    int SentimentLikes,
    int SentimentDislikes,
    IReadOnlyList<PublicProposalVoteDto>? ProposalVotes = null,
    IReadOnlyList<PublicCandidateVoteDto>? CandidateVotes = null);

/// <summary>One publicly attributed proposal vote.</summary>
/// <param name="ProposalId">Proposal identifier.</param>
/// <param name="Title">Proposal title.</param>
/// <param name="ScopeLevel">Proposal territory scope level.</param>
/// <param name="CreatedAtUtc">When the vote was cast.</param>
public sealed record PublicProposalVoteDto(
    Guid ProposalId,
    string Title,
    string ScopeLevel,
    DateTime CreatedAtUtc);

/// <summary>One publicly attributed candidate vote.</summary>
/// <param name="CandidateId">Candidate identifier.</param>
/// <param name="CandidateName">Candidate full name.</param>
/// <param name="ElectionId">Election the vote belongs to.</param>
/// <param name="Points">Derived points contribution (0 while the candidate is not counted).</param>
/// <param name="IsCounted">Whether the candidate currently counts the vote.</param>
/// <param name="CreatedAtUtc">When the vote was cast.</param>
public sealed record PublicCandidateVoteDto(
    Guid CandidateId,
    string CandidateName,
    string ElectionId,
    int Points,
    bool IsCounted,
    DateTime CreatedAtUtc);
