using FSH.Modules.Civic.Contracts.Dtos;
using Mediator;

namespace FSH.Modules.Civic.Contracts.v1.Profiles;

/// <summary>
/// Export the caller's own data (minimal original scope, ADR-0008).
/// Requires password re-authentication (step-up).
/// </summary>
public sealed record ExportMyDataCommand(string Password) : ICommand<MyDataExportDto>;

/// <summary>
/// Request erasure of the caller's account (ADR-0008): starts the 30-day
/// grace period — account stays usable, public profile is hidden, signing in
/// and cancelling remains possible. All three confirmations must be true and
/// the password is re-verified (step-up).
/// </summary>
public sealed record RequestAccountErasureCommand(
    string Password,
    bool ConfirmDeletion,
    bool ConfirmVotesDeleted,
    bool ConfirmIrreversible) : ICommand<CivicProfileDto>;

/// <summary>Cancel a pending erasure request during the grace period.</summary>
public sealed record CancelAccountErasureCommand : ICommand<CivicProfileDto>;
