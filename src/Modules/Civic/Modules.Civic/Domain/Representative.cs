using FSH.Framework.Core.Domain;

namespace FSH.Modules.Civic.Domain;

/// <summary>
/// A registered candidate profile. Platform-wide - candidates are not scoped to
/// a tenant, they are scoped to an electoral district, so the entity is marked
/// <see cref="IGlobalEntity"/>.
///
/// The district is referenced by id only: aggregate roots must not hold
/// navigation properties to other aggregates (enforced by Architecture.Tests).
/// </summary>
public sealed class Representative : AggregateRoot<Guid>, IGlobalEntity, ISoftDeletable
{
    public string FullName { get; private set; } = default!;

    public Guid ElectoralDistrictId { get; private set; }

    public string? Party { get; private set; }

    public string? Bio { get; private set; }

    public string? PhotoUrl { get; private set; }

    public string? Email { get; private set; }

    public bool IsActive { get; private set; } = true;

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? UpdatedAtUtc { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset? DeletedOnUtc { get; private set; }

    public string? DeletedBy { get; private set; }

    private Representative() { }

    /// <summary>Registers a candidate profile.</summary>
    public static Representative Register(
        string fullName,
        Guid electoralDistrictId,
        string? party,
        string? bio,
        string? photoUrl,
        string? email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentOutOfRangeException.ThrowIfEqual(electoralDistrictId, Guid.Empty);

        return new Representative
        {
            Id = Guid.CreateVersion7(),
            FullName = fullName.Trim(),
            ElectoralDistrictId = electoralDistrictId,
            Party = party?.Trim(),
            Bio = bio?.Trim(),
            PhotoUrl = photoUrl?.Trim(),
            Email = email?.Trim(),
            CreatedAtUtc = DateTime.UtcNow,
        };
    }

    /// <summary>Updates the public profile fields.</summary>
    public void Update(
        string fullName,
        Guid electoralDistrictId,
        string? party,
        string? bio,
        string? photoUrl,
        string? email,
        bool isActive)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentOutOfRangeException.ThrowIfEqual(electoralDistrictId, Guid.Empty);

        FullName = fullName.Trim();
        ElectoralDistrictId = electoralDistrictId;
        Party = party?.Trim();
        Bio = bio?.Trim();
        PhotoUrl = photoUrl?.Trim();
        Email = email?.Trim();
        IsActive = isActive;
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
