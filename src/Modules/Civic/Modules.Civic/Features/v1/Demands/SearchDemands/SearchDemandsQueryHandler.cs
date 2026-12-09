using FSH.Framework.Core.Context;
using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Demands;
using FSH.Modules.Civic.Data;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Demands.SearchDemands;

public sealed class SearchDemandsQueryHandler(CivicDbContext dbContext, ICurrentUser currentUser)
    : IQueryHandler<SearchDemandsQuery, PagedResponse<DemandDto>>
{
    public async ValueTask<PagedResponse<DemandDto>> Handle(
        SearchDemandsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        int page = query.PageNumber < 1 ? 1 : query.PageNumber;
        int size = query.PageSize is < 1 or > 100 ? 20 : query.PageSize;
        Guid userId = currentUser.IsAuthenticated() ? currentUser.GetUserId() : Guid.Empty;

        var demands = dbContext.Demands.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            string term = query.Search.Trim();
            demands = demands.Where(d =>
                EF.Functions.ILike(d.Title, $"%{term}%") ||
                EF.Functions.ILike(d.Description, $"%{term}%"));
        }

        demands = ApplySort(demands, query.SortBy, query.SortDir);

        long total = await demands.LongCountAsync(cancellationToken).ConfigureAwait(false);

        var items = await demands
            .Skip(PaginationExtensions.GetOffset(page, size))
            .Take(size)
            .Select(d => new DemandDto(
                d.Id,
                d.Title,
                d.Description,
                d.IsOpen,
                dbContext.DemandVotes.Count(v => v.DemandId == d.Id),
                userId != Guid.Empty &&
                    dbContext.DemandVotes.Any(v => v.DemandId == d.Id && v.UserId == userId),
                d.CreatedAtUtc))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return new PagedResponse<DemandDto>
        {
            Items = items,
            PageNumber = page,
            PageSize = size,
            TotalCount = total,
            TotalPages = (int)Math.Ceiling(total / (double)size),
        };
    }

    private IQueryable<Domain.Demand> ApplySort(
        IQueryable<Domain.Demand> demands,
        string? sortBy,
        string? sortDir)
    {
        bool desc = sortBy is null || string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase);

        return (sortBy?.ToUpperInvariant()) switch
        {
            "VOTES" => desc
                ? demands.OrderByDescending(d => dbContext.DemandVotes.Count(v => v.DemandId == d.Id))
                : demands.OrderBy(d => dbContext.DemandVotes.Count(v => v.DemandId == d.Id)),
            "TITLE" => desc
                ? demands.OrderByDescending(d => d.Title)
                : demands.OrderBy(d => d.Title),
            _ => desc
                ? demands.OrderByDescending(d => d.CreatedAtUtc)
                : demands.OrderBy(d => d.CreatedAtUtc),
        };
    }
}
