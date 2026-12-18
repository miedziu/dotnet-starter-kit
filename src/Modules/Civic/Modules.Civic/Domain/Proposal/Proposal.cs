using FSH.Framework.Core.Domain;

namespace FSH.Modules.Civic.Domain;

/// <summary>
/// TERC/SIMC level a proposal is scoped to. City is the optional level below
/// the commune (a SIMC locality; ADR-0010).
/// </summary>
public enum ProposalScopeLevel
{
    None = 0,
    Country = 1,
    Voivodeship = 2,
    District = 3,
    Commune = 4,
    City = 5,
}

/// <summary>Whether a proposal stays open indefinitely or ends on its end date.</summary>
public enum ProposalType
{
    None = 0,
    Perpetual = 1,
    Dated = 2,
}

/// <summary>
/// A civic proposal scoped to a Territory. User-created proposals start
/// Pending until approver reputation publishes them; Admin/system proposals
/// start Published with no author. Platform-wide data, so it opts out of
/// tenant isolation with <see cref="IGlobalEntity"/>.
/// </summary>
public sealed class Proposal : AggregateRoot<Guid>, IGlobalEntity, ISoftDeletable
{
    public string Title { get; private set; } = default!;

    public string Description { get; private set; } = default!;

    /// <summary>Optional long-form markdown body, rendered sanitized.</summary>
    public string? BodyMarkdown { get; private set; }

    public ProposalScopeLevel ScopeLevel { get; private set; }

    /// <summary>TERC code (or Country id) of the scoped territory node.</summary>
    public int ScopeId { get; private set; }

    public ProposalType ProposalType { get; private set; }

    /// <summary>Required for Dated proposals; always null for Perpetual ones.</summary>
    public DateTime? EndDateUtc { get; private set; }

    /// <summary>False while Pending approval; visibility axis, separate from open/closed.</summary>
    public bool IsPublished { get; private set; }

    /// <summary>Admin override: closes voting regardless of type or end date.</summary>
    public bool IsAdminClosed { get; private set; }

    /// <summary>Creator's internal id, or null for Admin/system proposals (no author saved).</summary>
    public int? AuthorUserIntId { get; private set; }

    /// <summary>Creator reputation (floored at 0) snapshotted at creation, for the approval sum.</summary>
    public int CreatorReputationWeight { get; private set; }

    /// <summary>Whether the +1 accepted-proposal reputation bonus has been granted.</summary>
    public bool AcceptanceBonusApplied { get; private set; }

    /// <summary>Latched while the net-Disapprove penalty is applied; clears when net falls to 2.</summary>
    public bool PenaltyLatchActive { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? UpdatedAtUtc { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset? DeletedOnUtc { get; private set; }

    public string? DeletedBy { get; private set; }

    private Proposal() { }

    /// <summary>Whether voting is currently open (published, not admin-closed, not ended).</summary>
    public bool IsOpenAt(DateTime utcNow) =>
        IsPublished &&
        !IsAdminClosed &&
        (ProposalType == ProposalType.Perpetual || (EndDateUtc is not null && EndDateUtc.Value > utcNow));

    /// <summary>Backwards-compatible factory: a published, perpetual, country-wide proposal with no author.</summary>
    public static Proposal Publish(string title, string description) =>
        Create(title, description, ProposalScopeLevel.Country, Country.PolandId, ProposalType.Perpetual, null, null, 0, isPublished: true);

    public static Proposal Create(
        string title,
        string description,
        ProposalScopeLevel scopeLevel,
        int scopeId,
        ProposalType proposalType,
        DateTime? endDateUtc,
        int? authorUserIntId,
        int creatorReputationWeight,
        bool isPublished,
        string? bodyMarkdown = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentOutOfRangeException.ThrowIfLessThan(scopeId, 1);
        if (proposalType == ProposalType.Dated && endDateUtc is null)
        {
            throw new ArgumentException("A dated proposal requires an end date.", nameof(endDateUtc));
        }

        if (proposalType == ProposalType.Perpetual && endDateUtc is not null)
        {
            throw new ArgumentException("A perpetual proposal has no end date.", nameof(endDateUtc));
        }

        return new Proposal
        {
            Id = Guid.CreateVersion7(),
            Title = title.Trim(),
            Description = description.Trim(),
            BodyMarkdown = NormalizeBodyMarkdown(bodyMarkdown),
            ScopeLevel = scopeLevel,
            ScopeId = scopeId,
            ProposalType = proposalType,
            EndDateUtc = proposalType == ProposalType.Perpetual ? null : endDateUtc,
            IsPublished = isPublished,
            AuthorUserIntId = authorUserIntId,
            CreatorReputationWeight = Math.Max(0, creatorReputationWeight),
            CreatedAtUtc = DateTime.UtcNow,
        };
    }

    /// <summary>Publishes a pending proposal (approval threshold reached or moderator solo).</summary>
    public void PublishNow()
    {
        IsPublished = true;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Grants the one-off acceptance bonus guard. Returns false if already applied.</summary>
    public bool TryMarkAcceptanceBonusApplied()
    {
        if (AcceptanceBonusApplied) return false;
        AcceptanceBonusApplied = true;
        UpdatedAtUtc = DateTime.UtcNow;
        return true;
    }

    public void SetPenaltyLatch(bool active)
    {
        PenaltyLatchActive = active;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Edits the text. Scope, type, visibility and voting state are unchanged.</summary>
    public void Update(string title, string description, string? bodyMarkdown = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        Title = title.Trim();
        Description = description.Trim();
        BodyMarkdown = NormalizeBodyMarkdown(bodyMarkdown);
        UpdatedAtUtc = DateTime.UtcNow;
    }

    internal static string? NormalizeBodyMarkdown(string? bodyMarkdown) =>
        string.IsNullOrWhiteSpace(bodyMarkdown) ? null : bodyMarkdown.Trim();

    /// <summary>Changes a Dated proposal's end date. Author/Moderator right, any state.</summary>
    public void ChangeEndDate(DateTime endDateUtc)
    {
        if (ProposalType != ProposalType.Dated)
        {
            throw new InvalidOperationException("A perpetual proposal has no end date to change.");
        }

        EndDateUtc = endDateUtc;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Admin override: closes voting regardless of type or end date. Idempotent.</summary>
    public void Close()
    {
        if (IsAdminClosed) return;
        IsAdminClosed = true;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Admin override: reopens voting (still subject to published/end-date state).</summary>
    public void Reopen()
    {
        if (!IsAdminClosed) return;
        IsAdminClosed = false;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Soft-deletes (moderator hide). The save interceptor stamps the deletion audit fields.</summary>
    public void SoftDelete()
    {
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
