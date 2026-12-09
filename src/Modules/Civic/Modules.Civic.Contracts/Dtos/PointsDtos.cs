namespace FSH.Modules.Civic.Contracts.Dtos;

/// <summary>
/// The caller's current points position. The balance is derived, never stored:
/// it is the referral count multiplied by the current referral point value,
/// unless the caller has already committed it to a representative vote.
/// </summary>
public sealed record MyPointsDto(
    int Balance,
    int ReferralCount,
    int ReferralPointValue,
    int ReferralVoteCount,
    int? MyReferralVote,
    Guid? RepresentativeId,
    string? RepresentativeName);

/// <summary>Public support totals for one representative.</summary>
public sealed record RepresentativeSupportDto(
    Guid RepresentativeId,
    string RepresentativeName,
    int VoterCount,
    int TotalPoints,
    int MyContribution);
