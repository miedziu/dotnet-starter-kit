using FSH.Modules.Civic.Contracts.Dtos;
using Mediator;

namespace FSH.Modules.Civic.Contracts.v1.Profiles;

/// <summary>Fetch the signed-in user's civic profile. Requires authentication.</summary>
public sealed record GetMyCivicProfileQuery : IQuery<CivicProfileDto>;

/// <summary>
/// Fetch a Registered user's public profile by handle. Public: only
/// basic data, publicly attributed votes and private-vote counts are exposed.
/// </summary>
/// <param name="UserName">Public handle chosen at registration.</param>
public sealed record GetPublicUserProfileQuery(string UserName) : IQuery<PublicUserProfileDto>;

/// <summary>
/// Change the Registered user's Territory after registration. District-changing
/// moves are counted forever and increasingly delayed; while a wait is active
/// every address change is blocked.
/// </summary>
public sealed record ChangeTerritoryCommand(
    int VoivodeshipCode,
    int DistrictCode,
    int? CommuneCode = null,
    int? CityCode = null) : ICommand<CivicProfileDto>;

/// <summary>
/// Admin-only: set a user's reputation to an absolute value in [-128, 127]
/// (e.g. -127 for a detected bot, 1 to restore). No notification is sent.
/// </summary>
/// <summary>
/// Set the caller's per-type vote-visibility defaults. Applies to future
/// votes only; existing votes keep their per-vote choice.
/// </summary>
public sealed record SetVoteVisibilityDefaultsCommand(
    bool ProposalVotesPublicByDefault,
    bool CandidateVotesPublicByDefault) : ICommand<CivicProfileDto>;

public sealed record SetReputationCommand(
    Guid UserId,
    sbyte Value) : ICommand<CivicProfileDto>;
