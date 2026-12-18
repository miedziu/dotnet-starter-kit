namespace FSH.Modules.Civic.Contracts.Dtos;

/// <summary>
/// Result of the anonymous first registration step. The caller is already
/// signed in at this point; the registration token authorises steps 2 and 3.
/// </summary>
public sealed record RegistrationStartedDto(
    Guid UserId,
    string RegistrationToken,
    string AccessToken,
    string RefreshToken,
    DateTime AccessTokenExpiresAt,
    DateTime RefreshTokenExpiresAt);

/// <summary>
/// Result of starting Civic registration for an already signed-in external-auth
/// user: only the opaque registration token for steps 2-3 (tokens already issued).
/// </summary>
/// <param name="RegistrationToken">Opaque single-use token carried in <c>X-Registration-Token</c>.</param>
public sealed record ExternalRegistrationStartedDto(string RegistrationToken);

/// <summary>
/// Current state of the signed-in user's civic profile, including reputation
/// (stored score in [-128, 127]), the never-resetting district-changing
/// address-move count and block timer, and the negative-reputation
/// proposal-creation delay.
/// </summary>
public sealed record CivicProfileDto(
    Guid UserId,
    string? UserName,
    string? DisplayName,
    string? FirstName,
    string? LastName,
    bool IsRegistrationComplete,
    int? VoivodeshipCode,
    int? DistrictCode,
    int? CommuneCode,
    int? CityCode,
    Guid? ElectoralDistrictId,
    sbyte Reputation = 1,
    byte AddressChangeCount = 0,
    DateTime? LastAddressChangeDateUtc = null,
    DateTime? AddressChangeBlockedUntilUtc = null,
    DateTime? NextProposalAllowedAtUtc = null,
    bool ProposalVotesPublicByDefault = false,
    bool CandidateVotesPublicByDefault = false,
    DateTime? DeletionRequestedAtUtc = null);
