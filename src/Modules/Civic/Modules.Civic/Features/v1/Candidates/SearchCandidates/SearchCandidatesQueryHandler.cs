using FSH.Framework.Core.Context;
using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Candidates;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Profiles;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Candidates.SearchCandidates;

public sealed class SearchCandidatesQueryHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    ICivicProfileIntIdResolver profileResolver): IQueryHandler<SearchCandidatesQuery, PagedResponse<CandidateDto>>
{
    public async ValueTask<PagedResponse<CandidateDto>> Handle(
        SearchCandidatesQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        int page = query.PageNumber < 1 ? 1 : query.PageNumber;
        int size = query.PageSize is < 1 or > 100 ? 20 : query.PageSize;

        ElectionDefinition? currentElection = CivicElections.CurrentAt(DateTimeOffset.UtcNow);
        string? currentElectionId = currentElection?.Id;

        int? viewerUserIntId = currentUser.IsAuthenticated()
            ? await profileResolver.ResolveAsync(
                    currentUser.GetUserId(),
                    cancellationToken)
                .ConfigureAwait(false)
            : null;

        // Only active candidates of the current election are listed. Soft-deleted
        // rows are already filtered by the BaseDbContext query filter.
        var q = dbContext.Candidates
            .AsNoTracking()
            .Where(c => c.IsActive && c.ElectionId == currentElectionId
                // ADR-0008: a candidacy whose owner requested erasure is hidden during grace.
                && !(viewerUserIntId != c.UserIntId && dbContext.UserProfiles.Any(p => p.Id == c.UserIntId && p.DeletionRequestedAtUtc != null)));

        if (query.ElectoralDistrictId is { } electoralDistrictId && electoralDistrictId != Guid.Empty)
        {
            q = q.Where(c => c.ElectoralDistrictId == electoralDistrictId);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            string pattern = LikePattern.ContainsPattern(query.Search.Trim());
            q = q.Where(c =>
                EF.Functions.ILike(c.FullName, pattern) ||
                EF.Functions.ILike(c.Party ?? string.Empty, pattern) ||
                EF.Functions.ILike(c.Bio ?? string.Empty, pattern) ||
                EF.Functions.ILike(c.BodyMarkdown ?? string.Empty, pattern));
        }

        if (!string.IsNullOrWhiteSpace(query.Tag))
        {
            string tag = Tag.Normalize(query.Tag);
            q = q.Where(c => dbContext.CandidateTags.Any(ct =>
                ct.CandidateId == c.Id
                && dbContext.Tags.Any(t => t.Id == ct.TagId && t.Name == tag)));
        }

        q = ApplySort(q, query.SortBy, query.SortDir);

        long total = await q.LongCountAsync(cancellationToken).ConfigureAwait(false);
        List<Candidate> rows = await q
            .Skip(PaginationExtensions.GetOffset(page, size))
            .Take(size)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        IReadOnlyList<CandidateDto> items = await CandidateDtoFactory
            .ToDtoListAsync(dbContext, rows, viewerUserIntId, cancellationToken)
            .ConfigureAwait(false);

        return new PagedResponse<CandidateDto>
        {
            Items = items,
            PageNumber = page,
            PageSize = size,
            TotalCount = total,
            TotalPages = (int)Math.Ceiling(total / (double)size),
        };
    }

    private static IQueryable<Candidate> ApplySort(
        IQueryable<Candidate> q,
        string? sortBy,
        string? sortDir)
    {
        bool desc = string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase);
        return (sortBy?.ToUpperInvariant()) switch
        {
            "CREATED" or "CREATEDATUTC" => desc
                ? q.OrderByDescending(c => c.CreatedAtUtc)
                : q.OrderBy(c => c.CreatedAtUtc),
            "DISTRICT" or "ELECTORALDISTRICT" => desc
                ? q.OrderByDescending(c => c.ElectoralDistrictId).ThenBy(c => c.FullName)
                : q.OrderBy(c => c.ElectoralDistrictId).ThenBy(c => c.FullName),
            _ => desc ? q.OrderByDescending(c => c.FullName) : q.OrderBy(c => c.FullName),
        };
    }
}
