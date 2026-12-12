using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Proposals;

/// <summary>
/// Keeps Tag rows and Proposal/Candidate join rows in sync with a normalized
/// tag list. Callers add/remove rows inside their own single SaveChanges.
/// </summary>
internal static class TagSync
{
    public static async Task<List<Tag>> EnsureTagsAsync(
        CivicDbContext dbContext,
        IReadOnlyList<string> normalizedNames,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(normalizedNames);

        if (normalizedNames.Count == 0)
        {
            return [];
        }

        List<Tag> existing = await dbContext.Tags
            .Where(t => normalizedNames.Contains(t.Name))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var byName = existing.ToDictionary(t => t.Name, StringComparer.Ordinal);
        var result = new List<Tag>(normalizedNames.Count);
        foreach (string name in normalizedNames)
        {
            if (!byName.TryGetValue(name, out Tag? tag))
            {
                tag = Tag.Create(name);
                dbContext.Tags.Add(tag);
                byName[name] = tag;
            }

            result.Add(tag);
        }

        return result;
    }

    public static async Task SyncProposalTagsAsync(
        CivicDbContext dbContext,
        Guid proposalId,
        IReadOnlyList<string>? rawNames,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        List<ProposalTag> current = await dbContext.ProposalTags
            .Where(pt => pt.ProposalId == proposalId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (rawNames is null)
        {
            return;
        }

        IReadOnlyList<string> names = Tag.NormalizeList(rawNames);
        List<Tag> tags = await EnsureTagsAsync(dbContext, names, cancellationToken).ConfigureAwait(false);
        var wantedIds = new HashSet<Guid>(tags.Select(t => t.Id));

        foreach (ProposalTag row in current)
        {
            if (!wantedIds.Contains(row.TagId))
            {
                dbContext.ProposalTags.Remove(row);
            }
        }

        var presentIds = new HashSet<Guid>(current
            .Where(row => wantedIds.Contains(row.TagId))
            .Select(row => row.TagId));
        foreach (Tag tag in tags)
        {
            if (!presentIds.Contains(tag.Id))
            {
                dbContext.ProposalTags.Add(ProposalTag.Create(proposalId, tag.Id));
            }
        }
    }

    public static async Task SyncCandidateTagsAsync(
        CivicDbContext dbContext,
        Guid candidateId,
        IReadOnlyList<string>? rawNames,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        List<CandidateTag> current = await dbContext.CandidateTags
            .Where(ct => ct.CandidateId == candidateId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (rawNames is null)
        {
            return;
        }

        IReadOnlyList<string> names = Tag.NormalizeList(rawNames);
        List<Tag> tags = await EnsureTagsAsync(dbContext, names, cancellationToken).ConfigureAwait(false);
        var wantedIds = new HashSet<Guid>(tags.Select(t => t.Id));

        foreach (CandidateTag row in current)
        {
            if (!wantedIds.Contains(row.TagId))
            {
                dbContext.CandidateTags.Remove(row);
            }
        }

        var presentIds = new HashSet<Guid>(current
            .Where(row => wantedIds.Contains(row.TagId))
            .Select(row => row.TagId));
        foreach (Tag tag in tags)
        {
            if (!presentIds.Contains(tag.Id))
            {
                dbContext.CandidateTags.Add(CandidateTag.Create(candidateId, tag.Id));
            }
        }
    }

    public static async Task<Dictionary<Guid, List<string>>> ProposalTagsByProposalAsync(
        CivicDbContext dbContext,
        IReadOnlyList<Guid> proposalIds,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        if (proposalIds.Count == 0)
        {
            return [];
        }

        List<ProposalTag> rows = await dbContext.ProposalTags
            .AsNoTracking()
            .Where(pt => proposalIds.Contains(pt.ProposalId))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        if (rows.Count == 0)
        {
            return [];
        }

        List<Tag> tags = await dbContext.Tags
            .AsNoTracking()
            .Where(t => rows.Select(r => r.TagId).Contains(t.Id))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        Dictionary<Guid, string> tagNames = tags.ToDictionary(t => t.Id, t => t.Name);

        var result = new Dictionary<Guid, List<string>>();
        foreach (ProposalTag row in rows)
        {
            if (!tagNames.TryGetValue(row.TagId, out string? name))
            {
                continue;
            }

            if (!result.TryGetValue(row.ProposalId, out List<string>? list))
            {
                list = [];
                result[row.ProposalId] = list;
            }

            list.Add(name);
        }

        foreach (List<string> list in result.Values)
        {
            list.Sort(StringComparer.Ordinal);
        }

        return result;
    }

    public static async Task<Dictionary<Guid, List<string>>> CandidateTagsByCandidateAsync(
        CivicDbContext dbContext,
        IReadOnlyList<Guid> candidateIds,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        if (candidateIds.Count == 0)
        {
            return [];
        }

        List<CandidateTag> rows = await dbContext.CandidateTags
            .AsNoTracking()
            .Where(ct => candidateIds.Contains(ct.CandidateId))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        if (rows.Count == 0)
        {
            return [];
        }

        List<Tag> tags = await dbContext.Tags
            .AsNoTracking()
            .Where(t => rows.Select(r => r.TagId).Contains(t.Id))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        Dictionary<Guid, string> tagNames = tags.ToDictionary(t => t.Id, t => t.Name);

        var result = new Dictionary<Guid, List<string>>();
        foreach (CandidateTag row in rows)
        {
            if (!tagNames.TryGetValue(row.TagId, out string? name))
            {
                continue;
            }

            if (!result.TryGetValue(row.CandidateId, out List<string>? list))
            {
                list = [];
                result[row.CandidateId] = list;
            }

            list.Add(name);
        }

        foreach (List<string> list in result.Values)
        {
            list.Sort(StringComparer.Ordinal);
        }

        return result;
    }
}
