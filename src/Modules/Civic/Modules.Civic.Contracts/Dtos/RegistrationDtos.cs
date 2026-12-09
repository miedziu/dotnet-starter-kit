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

/// <summary>Current state of the signed-in user's civic profile.</summary>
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
    Guid? ElectoralDistrictId,
    string? ReferralCode);
