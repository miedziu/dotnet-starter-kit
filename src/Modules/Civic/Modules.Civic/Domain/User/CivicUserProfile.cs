using FSH.Framework.Core.Domain;

namespace FSH.Modules.Civic.Domain;

/// <summary>
/// The Civic-side profile for an Identity user. Owned by the Civic module
/// because it carries the civic registration state (TERC unit, electoral
/// district, display username, reputation) that Identity has no concept of.
///
/// Keyed by the Identity user's internal integer id (<c>FshUser.Id</c>,
/// copied at registration), so there is exactly one row per account. The
/// external Guid/string Identity id is never stored on the profile.
/// Steps 2 and 3 of registration are keyed by the opaque
/// <see cref="RegistrationToken"/>, which is cleared once registration
/// completes. A profile with <see cref="IsRegistrationComplete"/> set is a
/// Registered user and may vote, post, propose and stand as a Candidate.
/// </summary>
public sealed class CivicUserProfile : BaseEntity<int>, IGlobalEntity
{
    public const sbyte MinimumReputation = -128;
    public const sbyte MaximumReputation = 127;
    public const int ModeratorReputationThreshold = 20;

    /// <summary>Opaque single-use token carried in <c>X-Registration-Token</c>.</summary>
    public string? RegistrationToken { get; private set; }

    public DateTime? RegistrationTokenExpiresAtUtc { get; private set; }

    public bool IsRegistrationComplete { get; private set; }

    /// <summary>Completion timestamp; anchors the negative-reputation proposal delay.</summary>
    public DateTime? RegistrationCompletedAtUtc { get; private set; }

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

    /// <summary>
    /// Stored standing score in [-128, 127]. Starts at 1 (or -128 for a
    /// bot-like requiredName registration), gains +1 per accepted own proposal
    /// and loses points for penalised queued proposals; referrals never affect it.
    /// </summary>
    public sbyte Reputation { get; private set; } = 1;

    /// <summary>When an Admin last set <see cref="Reputation"/> directly; anchors its creation delay.</summary>
    public DateTime? LastAdminReputationChangeAtUtc { get; private set; }

    /// <summary>Default public attribution for new ProposalVotes (per-vote choice overrides).</summary>
    public bool ProposalVotesPublicByDefault { get; private set; }

    /// <summary>Default public attribution for new CandidateVotes (per-vote choice overrides).</summary>
    public bool CandidateVotesPublicByDefault { get; private set; }

    /// <summary>Number of district-changing address moves ever made. Never resets.</summary>
    public byte AddressChangeCount { get; private set; }

    /// <summary>Date of the last district-changing address move; all waits run from here.</summary>
    public DateTime? LastAddressChangeDateUtc { get; private set; }

    public bool IsModerator => Reputation >= ModeratorReputationThreshold;

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? UpdatedAtUtc { get; private set; }

    private CivicUserProfile() { }

    public static CivicUserProfile StartRegistration(
        int userIntId,
        string registrationToken,
        DateTime expiresAtUtc,
        bool requiredNameFilled = false)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(userIntId);
        ArgumentException.ThrowIfNullOrWhiteSpace(registrationToken);

        return new CivicUserProfile
        {
            Id = userIntId,
            RegistrationToken = registrationToken,
            RegistrationTokenExpiresAtUtc = expiresAtUtc,
            Reputation = requiredNameFilled ? MinimumReputation : (sbyte)1,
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

    /// <summary>Records an applied district-changing address move (count never resets).</summary>
    public void RegisterDistrictChange(DateTime utcNow)
    {
        if (AddressChangeCount < byte.MaxValue)
        {
            AddressChangeCount++;
        }

        LastAddressChangeDateUtc = utcNow;
        UpdatedAtUtc = utcNow;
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
        RegistrationCompletedAtUtc = DateTime.UtcNow;
        RegistrationToken = null;
        RegistrationTokenExpiresAtUtc = null;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Adjusts reputation by a delta, saturating at the sbyte bounds.</summary>
    public void AdjustReputation(int delta)
    {
        int next = Math.Clamp(Reputation + delta, MinimumReputation, MaximumReputation);
        Reputation = (sbyte)next;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Sets reputation directly (Admin moderation). No notification is sent to the user.</summary>
    public void SetReputation(sbyte value)
    {
        Reputation = value;
        LastAdminReputationChangeAtUtc = DateTime.UtcNow;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Sets the per-type vote-visibility defaults applied to future votes only.</summary>
    public void SetVoteVisibilityDefaults(bool proposalVotesPublicByDefault, bool candidateVotesPublicByDefault)
    {
        ProposalVotesPublicByDefault = proposalVotesPublicByDefault;
        CandidateVotesPublicByDefault = candidateVotesPublicByDefault;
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
