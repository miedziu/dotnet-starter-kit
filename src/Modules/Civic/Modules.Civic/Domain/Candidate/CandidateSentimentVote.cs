using FSH.Framework.Core.Domain;

namespace FSH.Modules.Civic.Domain;

/// <summary>Informational like/dislike on a Candidate. None is the withdrawn state (row retained).</summary>
public enum CandidateSentiment
{
    None = 0,
    Like = 1,
    Dislike = -1,
}

/// <summary>
/// A user's informational sentiment on one Candidate, separate from the
/// points-committing CandidateVote and moving no points. The vote identity is
/// always private (aggregates only, ADR-0006); an attached note is public
/// without author attribution. One row per (Candidate, user); withdrawing
/// sets <see cref="CandidateSentiment.None"/> and clears the note so the 30s
/// change cooldown keeps anchoring on <see cref="UpdatedAtUtc"/>.
/// <see cref="ModerationPenaltyApplied"/> guarantees the Admin-delete
/// −5 reputation penalty is charged at most once per row.
/// </summary>
public sealed class CandidateSentimentVote : IGlobalEntity
{
    public const int MaxNoteLength = 2000;

    public Guid Id { get; private set; }

    public Guid CandidateId { get; private set; }

    public int UserIntId { get; private set; }

    public CandidateSentiment Sentiment { get; private set; }

    public string? Note { get; private set; }

    public bool ModerationPenaltyApplied { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? UpdatedAtUtc { get; private set; }

    private CandidateSentimentVote() { }

    public static CandidateSentimentVote Cast(
        Guid candidateId,
        int userIntId,
        CandidateSentiment sentiment,
        string? note)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(candidateId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(userIntId);

        return new CandidateSentimentVote
        {
            Id = Guid.CreateVersion7(),
            CandidateId = candidateId,
            UserIntId = userIntId,
            Sentiment = sentiment,
            Note = NormalizeNote(sentiment, note),
            CreatedAtUtc = DateTime.UtcNow,
        };
    }

    /// <summary>Records a new value/note pair (including None on withdraw) and stamps the change.</summary>
    public void Record(CandidateSentiment sentiment, string? note)
    {
        Sentiment = sentiment;
        Note = NormalizeNote(sentiment, note);
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Admin moderation: replaces the note text (redaction). No penalty implication.</summary>
    public void UpdateNote(string? note)
    {
        Note = NormalizeNote(Sentiment, note);
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Admin moderation: clears the note. Returns true when a note was present.</summary>
    public bool ClearNote()
    {
        bool hadNote = Note is not null;
        Note = null;
        UpdatedAtUtc = DateTime.UtcNow;
        return hadNote;
    }

    /// <summary>Marks the one-off Admin-delete penalty as charged. Returns false when already charged.</summary>
    public bool TryMarkModerationPenaltyApplied()
    {
        if (ModerationPenaltyApplied)
        {
            return false;
        }

        ModerationPenaltyApplied = true;
        return true;
    }

    internal static string? NormalizeNote(CandidateSentiment sentiment, string? note)
    {
        if (sentiment == CandidateSentiment.None || string.IsNullOrWhiteSpace(note))
        {
            return null;
        }

        string trimmed = note.Trim();
        return trimmed.Length <= MaxNoteLength ? trimmed : trimmed[..MaxNoteLength];
    }
}
