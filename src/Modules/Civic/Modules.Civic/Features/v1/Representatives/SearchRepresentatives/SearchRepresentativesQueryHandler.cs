using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Representatives;
using FSH.Modules.Civic.Data;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Representatives.SearchRepresentatives;

public sealed class SearchRepresentativesQueryHandler(CivicDbContext dbContext)
    : IQueryHandler<SearchRepresentativesQuery, PagedResponse<RepresentativeDto>>
{
    public async ValueTask<PagedResponse<RepresentativeDto>> Handle(
        SearchRepresentativesQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        int page = query.PageNumber < 1 ? 1 : query.PageNumber;
        int size = query.PageSize is < 1 or > 100 ? 20 : query.PageSize;

        // Only active, live profiles are public. Soft-deleted rows are already
        // filtered out by the BaseDbContext query filter.
        var q = dbContext.Representatives
            .AsNoTracking()
            .Where(r => r.IsActive);

        if (query.ElectoralDistrictId is { } electoralDistrictId && electoralDistrictId != Guid.Empty)
        {
            q = q.Where(r => r.ElectoralDistrictId == electoralDistrictId);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            string term = query.Search.Trim();
            q = q.Where(r =>
                EF.Functions.ILike(r.FullName, $"%{term}%") ||
                EF.Functions.ILike(r.Party ?? string.Empty, $"%{term}%"));
        }

        q = ApplySort(q, query.SortBy, query.SortDir);

        long total = await q.LongCountAsync(cancellationToken).ConfigureAwait(false);
        var rows = await q
            .Skip(PaginationExtensions.GetOffset(page, size))
            .Take(size)
            .Select(r => new
            {
                r.Id,
                r.FullName,
                r.ElectoralDistrictId,
                r.Party,
                r.Bio,
                r.PhotoUrl,
                r.Email,
                r.IsActive,
                r.CreatedAtUtc,
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var districtIds = rows.Select(r => r.ElectoralDistrictId).Distinct().ToList();
        var districts = await dbContext.ElectoralDistricts
            .AsNoTracking()
            .Where(d => districtIds.Contains(d.Id))
            .Select(d => new { d.Id, d.Number, d.Name })
            .ToDictionaryAsync(d => d.Id, cancellationToken)
            .ConfigureAwait(false);

        var items = rows.Select(r =>
        {
            districts.TryGetValue(r.ElectoralDistrictId, out var district);
            return new RepresentativeDto(
                r.Id,
                r.FullName,
                r.ElectoralDistrictId,
                district?.Number ?? 0,
                district?.Name ?? string.Empty,
                r.Party,
                r.Bio,
                r.PhotoUrl,
                r.Email,
                r.IsActive,
                r.CreatedAtUtc);
        }).ToList();

        return new PagedResponse<RepresentativeDto>
        {
            Items = items,
            PageNumber = page,
            PageSize = size,
            TotalCount = total,
            TotalPages = (int)Math.Ceiling(total / (double)size),
        };
    }

    // Whitelist + safe default: unknown keys fall back to name ascending so a
    // caller can't probe the entity shape or trigger a translation error.
    private static IQueryable<Domain.Representative> ApplySort(
        IQueryable<Domain.Representative> q,
        string? sortBy,
        string? sortDir)
    {
        bool desc = string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase);
        return (sortBy?.ToUpperInvariant()) switch
        {
            "CREATED" or "CREATEDATUTC" => desc
                ? q.OrderByDescending(r => r.CreatedAtUtc)
                : q.OrderBy(r => r.CreatedAtUtc),
            "DISTRICT" or "ELECTORALDISTRICT" => desc
                ? q.OrderByDescending(r => r.ElectoralDistrictId).ThenBy(r => r.FullName)
                : q.OrderBy(r => r.ElectoralDistrictId).ThenBy(r => r.FullName),
            _ => desc ? q.OrderByDescending(r => r.FullName) : q.OrderBy(r => r.FullName),
        };
    }
}
