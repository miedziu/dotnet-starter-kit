using FSH.Framework.Core.Domain;

namespace FSH.Modules.Civic.Domain;

/// <summary>
/// A free-form normalized tag shared by Proposals and Candidates. Names are
/// stored normalized (trimmed, lower-cased, whitespace collapsed) and unique.
/// </summary>
public sealed class Tag : IGlobalEntity
{
    public const int MaxNameLength = 30;

    public const int MaxTagsPerEntity = 10;

    public Guid Id { get; private set; }

    public string Name { get; private set; } = default!;

    private Tag() { }

    public static Tag Create(string name)
    {
        string normalized = Normalize(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(normalized);

        return new Tag
        {
            Id = Guid.CreateVersion7(),
            Name = normalized,
        };
    }

    /// <summary>Normalizes a raw tag name for storage and comparison.</summary>
    public static string Normalize(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return string.Empty;
        }

        string lowered = new string(name.Trim().Select(char.ToLowerInvariant).ToArray());
        return string.Join(' ', lowered.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>Normalizes a raw tag list: drops empties, de-duplicates, caps the count.</summary>
    public static IReadOnlyList<string> NormalizeList(IEnumerable<string>? names)
    {
        if (names is null)
        {
            return [];
        }

        var result = new List<string>();
        foreach (string raw in names)
        {
            string normalized = Normalize(raw);
            if (normalized.Length > 0 && !result.Contains(normalized))
            {
                result.Add(normalized);
            }
        }

        return result.Count > MaxTagsPerEntity ? result[..MaxTagsPerEntity] : result;
    }
}

/// <summary>Join row linking one Proposal to one Tag.</summary>
public sealed class ProposalTag : IGlobalEntity
{
    public Guid ProposalId { get; private set; }

    public Guid TagId { get; private set; }

    private ProposalTag() { }

    public static ProposalTag Create(Guid proposalId, Guid tagId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(proposalId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(tagId, Guid.Empty);

        return new ProposalTag
        {
            ProposalId = proposalId,
            TagId = tagId,
        };
    }
}

/// <summary>Join row linking one Candidate to one Tag.</summary>
public sealed class CandidateTag : IGlobalEntity
{
    public Guid CandidateId { get; private set; }

    public Guid TagId { get; private set; }

    private CandidateTag() { }

    public static CandidateTag Create(Guid candidateId, Guid tagId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(candidateId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(tagId, Guid.Empty);

        return new CandidateTag
        {
            CandidateId = candidateId,
            TagId = tagId,
        };
    }
}
