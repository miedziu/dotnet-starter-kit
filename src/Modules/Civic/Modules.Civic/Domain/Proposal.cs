using FSH.Framework.Core.Domain;

namespace FSH.Modules.Civic.Domain;

/// <summary>
/// A civic proposal that signed-in users can vote on. Platform-wide data, so it
/// opts out of tenant isolation with <see cref="IGlobalEntity"/>.
/// </summary>
public sealed class Proposal : AggregateRoot<Guid>, IGlobalEntity, ISoftDeletable
{
    public string Title { get; private set; } = default!;

    public string Description { get; private set; } = default!;

    public bool IsOpen { get; private set; } = true;

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? UpdatedAtUtc { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset? DeletedOnUtc { get; private set; }

    public string? DeletedBy { get; private set; }

    private Proposal() { }

    /// <summary>Publishes a proposal, open for voting.</summary>
    public static Proposal Publish(string title, string description)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        return new Proposal
        {
            Id = Guid.CreateVersion7(),
            Title = title.Trim(),
            Description = description.Trim(),
            CreatedAtUtc = DateTime.UtcNow,
        };
    }

    /// <summary>Edits the text. Voting state is unchanged.</summary>
    public void Update(string title, string description)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        Title = title.Trim();
        Description = description.Trim();
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Closes voting. Idempotent.</summary>
    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Reopens voting. Idempotent.</summary>
    public void Reopen()
    {
        if (IsOpen) return;
        IsOpen = true;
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
