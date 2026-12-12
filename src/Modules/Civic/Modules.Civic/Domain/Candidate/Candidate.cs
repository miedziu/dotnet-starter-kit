using FSH.Framework.Core.Domain;

namespace FSH.Modules.Civic.Domain;

/// <summary>
/// A candidate profile for one Election, created by a Registered user for
/// themselves (there is no admin on-behalf creation). Platform-wide —
/// candidates are not scoped to a tenant, they stand in an electoral
/// district, so the entity is marked <see cref="IGlobalEntity"/>.
///
/// The district and owner are referenced by id only: aggregate roots must
/// not hold navigation properties to other aggregates.
/// </summary>
public sealed class Candidate : AggregateRoot<Guid>, IGlobalEntity, ISoftDeletable
{
    public string FullName { get; private set; } = default!;

    public Guid ElectoralDistrictId { get; private set; }

    /// <summary>Code-record election this candidacy belongs to (see <c>CivicElections</c>).</summary>
    public string ElectionId { get; private set; } = default!;

    /// <summary>Owner Registered user's internal id (the profile's PK); unique per Election together with <see cref="ElectionId"/>.</summary>
    public int UserIntId { get; private set; }

    public string? Party { get; private set; }

    public string? Bio { get; private set; }

    /// <summary>Optional long-form markdown body, rendered sanitized.</summary>
    public string? BodyMarkdown { get; private set; }

    public string? PhotoUrl { get; private set; }

    public string? Email { get; private set; }

    /// <summary>False while withdrawn. Votes for an inactive candidate are retained but uncounted.</summary>
    public bool IsActive { get; private set; } = true;

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? UpdatedAtUtc { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset? DeletedOnUtc { get; private set; }

    public string? DeletedBy { get; private set; }

    private Candidate() { }

    /// <summary>Creates the owner's own candidate profile for an election.</summary>
    public static Candidate Register(
        string fullName,
        Guid electoralDistrictId,
        string electionId,
        int userIntId,
        string? party,
        string? bio,
        string? photoUrl,
        string? email,
        string? bodyMarkdown = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(electionId);
        ArgumentOutOfRangeException.ThrowIfEqual(electoralDistrictId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(userIntId);

        return new Candidate
        {
            Id = Guid.CreateVersion7(),
            FullName = fullName.Trim(),
            ElectoralDistrictId = electoralDistrictId,
            ElectionId = electionId,
            UserIntId = userIntId,
            Party = party?.Trim(),
            Bio = bio?.Trim(),
            BodyMarkdown = NormalizeBodyMarkdown(bodyMarkdown),
            PhotoUrl = photoUrl?.Trim(),
            Email = email?.Trim(),
            CreatedAtUtc = DateTime.UtcNow,
        };
    }

    /// <summary>Updates the public profile fields. District follows the owner's Territory, never edits.</summary>
    public void Update(
        string fullName,
        string? party,
        string? bio,
        string? photoUrl,
        string? email,
        string? bodyMarkdown = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);

        FullName = fullName.Trim();
        Party = party?.Trim();
        Bio = bio?.Trim();
        BodyMarkdown = NormalizeBodyMarkdown(bodyMarkdown);
        PhotoUrl = photoUrl?.Trim();
        Email = email?.Trim();
        UpdatedAtUtc = DateTime.UtcNow;
    }

    internal static string? NormalizeBodyMarkdown(string? bodyMarkdown) =>
        string.IsNullOrWhiteSpace(bodyMarkdown) ? null : bodyMarkdown.Trim();

    /// <summary>Moves the candidacy to a new electoral district after an approved address change.</summary>
    public void MoveElectoralDistrict(Guid electoralDistrictId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(electoralDistrictId, Guid.Empty);
        ElectoralDistrictId = electoralDistrictId;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Withdraws the candidacy: hidden from search, votes retained but uncounted.</summary>
    public void Withdraw()
    {
        IsActive = false;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Reactivates (also reversing a soft delete) while the election is still running.</summary>
    public void Reactivate()
    {
        IsActive = true;
        IsDeleted = false;
        DeletedOnUtc = null;
        DeletedBy = null;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Owner deletion: hidden everywhere, votes retained but uncounted.</summary>
    public void SoftDelete()
    {
        IsActive = false;
        IsDeleted = true;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Reverses a soft delete. Idempotent.</summary>
    public void Restore()
    {
        if (!IsDeleted) return;
        IsDeleted = false;
        DeletedOnUtc = null;
        DeletedBy = null;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
