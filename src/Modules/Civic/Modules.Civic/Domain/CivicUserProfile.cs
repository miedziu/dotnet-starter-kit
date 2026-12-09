using FSH.Framework.Core.Domain;

namespace FSH.Modules.Civic.Domain;

/// <summary>
/// The Civic-side profile for an Identity user. Owned by the Civic module
/// because it carries the civic registration state (TERC unit, electoral
/// district, display username) that Identity has no concept of.
///
/// Keyed by the Identity user id, so there is exactly one row per account.
/// Steps 2 and 3 of registration are keyed by the opaque
/// <see cref="RegistrationToken"/>, which is cleared once registration
/// completes.
/// </summary>
public sealed class CivicUserProfile : BaseEntity<Guid>, IGlobalEntity
{
    /// <summary>Opaque single-use token carried in <c>X-Registration-Token</c>.</summary>
    public string? RegistrationToken { get; private set; }

    public DateTime? RegistrationTokenExpiresAtUtc { get; private set; }

    public bool IsRegistrationComplete { get; private set; }

    /// <summary>User-chosen, unique display handle (not the Identity username).</summary>
    public string? UserName { get; private set; }

    public string? FirstName { get; private set; }

    public string? LastName { get; private set; }

    public string? DisplayName { get; private set; }

    public int? VoivodeshipCode { get; private set; }

    public int? DistrictCode { get; private set; }

    public int? CommuneCode { get; private set; }

    /// <summary>Resolved from <see cref="DistrictCode"/> via the powiat mapping.</summary>
    public Guid? ElectoralDistrictId { get; private set; }

    /// <summary>The referrer captured at step 1 via <c>/r/{username}</c>.</summary>
    public Guid? ReferredByUserId { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? UpdatedAtUtc { get; private set; }

    private CivicUserProfile() { }

    public static CivicUserProfile StartRegistration(
        Guid userId,
        string registrationToken,
        DateTime expiresAtUtc,
        Guid? referredByUserId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        ArgumentException.ThrowIfNullOrWhiteSpace(registrationToken);

        return new CivicUserProfile
        {
            Id = userId,
            RegistrationToken = registrationToken,
            RegistrationTokenExpiresAtUtc = expiresAtUtc,
            ReferredByUserId = referredByUserId,
            CreatedAtUtc = DateTime.UtcNow,
        };
    }

    public bool IsTokenValid(string token, DateTime utcNow) =>
        !IsRegistrationComplete &&
        RegistrationToken is not null &&
        RegistrationTokenExpiresAtUtc is not null &&
        RegistrationTokenExpiresAtUtc > utcNow &&
        string.Equals(RegistrationToken, token, StringComparison.Ordinal);

    public void SetTerritory(int voivodeshipCode, int districtCode, int communeCode, Guid? electoralDistrictId)
    {
        VoivodeshipCode = voivodeshipCode;
        DistrictCode = districtCode;
        CommuneCode = communeCode;
        ElectoralDistrictId = electoralDistrictId;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void CompleteRegistration(string userName, string firstName, string lastName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userName);
        ArgumentException.ThrowIfNullOrWhiteSpace(firstName);
        ArgumentException.ThrowIfNullOrWhiteSpace(lastName);

        UserName = userName.Trim();
        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        DisplayName = $"{FirstName} {LastName}".Trim();
        IsRegistrationComplete = true;
        RegistrationToken = null;
        RegistrationTokenExpiresAtUtc = null;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void EnsureStarted()
    {
        if (IsRegistrationComplete)
        {
            throw new InvalidOperationException("Registration is already complete.");
        }
    }
}
