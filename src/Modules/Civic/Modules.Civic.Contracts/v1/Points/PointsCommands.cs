using FSH.Modules.Civic.Contracts.Dtos;
using Mediator;

namespace FSH.Modules.Civic.Contracts.v1.Points;

/// <summary>Fetch the caller's points position.</summary>
public sealed record GetMyPointsQuery : IQuery<MyPointsDto>;

/// <summary>Cast or change the caller's referral-value vote (10-20).</summary>
/// <param name="Value">Proposed referral value, 10-20 inclusive.</param>
public sealed record CastReferralValueVoteCommand(int Value) : ICommand<MyPointsDto>;

/// <summary>Commit the caller's whole balance to one representative.</summary>
/// <param name="RepresentativeId">Chosen representative.</param>
public sealed record CastRepresentativeVoteCommand(Guid RepresentativeId) : ICommand<MyPointsDto>;

/// <summary>Withdraw the caller's representative vote and free the balance.</summary>
public sealed record WithdrawRepresentativeVoteCommand : ICommand<MyPointsDto>;

/// <summary>Public support totals for one representative.</summary>
/// <param name="RepresentativeId">Representative to inspect.</param>
public sealed record GetRepresentativeSupportQuery(Guid RepresentativeId)
    : IQuery<RepresentativeSupportDto>;
