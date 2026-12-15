namespace FSH.Modules.Civic.Contracts.Dtos;

/// <summary>
/// The caller's current points position. The balance is derived, never stored:
/// 5 Base points plus the referral count multiplied by the current referral
/// point value, unless the caller has committed it all to a counted
/// CandidateVote in the current election.
/// </summary>
/// <param name="Balance">Points available to commit (0 while committed to a counted candidate).</param>
/// <param name="BasePoints">Base points granted on completing registration (0 without a completed profile).</param>
/// <param name="EarnedPoints">Referral-derived points (referral count × current value).</param>
/// <param name="ReferralCount">How many users this caller has referred.</param>
/// <param name="ReferralPointValue">Current value of one referral.</param>
/// <param name="ReferralVoteCount">Total referral-value votes cast platform-wide.</param>
/// <param name="MyReferralVote">Caller's own referral-value vote, when cast.</param>
/// <param name="CandidateId">Candidate of the caller's current-election vote row, when one exists.</param>
/// <param name="CandidateName">Display name of that candidate.</param>
/// <param name="CandidateVoteReleased">Whether that vote's candidate is withdrawn/deleted, so the vote is released but retained.</param>
/// <param name="CandidateVoteIsPublic">Whether the caller's vote is publicly attributed.</param>
public sealed record MyPointsDto(
    int Balance,
    int BasePoints,
    int EarnedPoints,
    int ReferralCount,
    int ReferralPointValue,
    int ReferralVoteCount,
    int? MyReferralVote,
    Guid? CandidateId,
    string? CandidateName,
    bool CandidateVoteReleased,
    bool CandidateVoteIsPublic = false);

/// <summary>Public support totals for one candidate. Uncounted (withdrawn) candidates report zeros.</summary>
public sealed record CandidateSupportDto(
    Guid CandidateId,
    string CandidateName,
    int VoterCount,
    int TotalPoints,
    int MyContribution,
    IReadOnlyList<CandidatePublicVoterDto>? PublicVoters = null,
    bool MyVoteIsPublic = false);

/// <summary>One publicly attributed CandidateVote with its derived points contribution.</summary>
/// <param name="UserName">Voter public handle; null when the profile no longer exists.</param>
/// <param name="Points">Derived points contribution.</param>
public sealed record CandidatePublicVoterDto(string? UserName, int Points);
