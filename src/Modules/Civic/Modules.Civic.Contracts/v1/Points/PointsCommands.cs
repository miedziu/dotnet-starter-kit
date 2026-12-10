using FSH.Modules.Civic.Contracts.Dtos;
using Mediator;

namespace FSH.Modules.Civic.Contracts.v1.Points;

/// <summary>Fetch the caller's points position.</summary>
public sealed record GetMyPointsQuery : IQuery<MyPointsDto>;

/// <summary>Cast or change the caller's referral-value vote (10-20).</summary>
/// <param name="Value">Proposed referral value, 10-20 inclusive.</param>
public sealed record CastReferralValueVoteCommand(int Value) : ICommand<MyPointsDto>;
