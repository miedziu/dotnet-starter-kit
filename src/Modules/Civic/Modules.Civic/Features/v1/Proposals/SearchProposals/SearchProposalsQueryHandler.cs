using FSH.Framework.Core.Context;
using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Proposals;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Features.v1.Profiles;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Proposals.SearchProposals;

public sealed class SearchProposalsQueryHandler(CivicDbContext dbContext, ICurrentUser currentUser)
    : IQueryHandler<SearchProposalsQuery, PagedResponse<ProposalDto>>
{
    public async ValueTask<PagedResponse<ProposalDto>> Handle(
        SearchProposalsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        int page = query.PageNumber < 1 ? 1 : query.PageNumber;
        int size = query.PageSize is < 1 or > 100 ? 20 : query.PageSize;
        Guid userId = currentUser.IsAuthenticated() ? currentUser.GetUserId() : Guid.Empty;
        int? viewerIntId = userId == Guid.Empty
            ? null
            : await CivicProfileIntIdResolver.ResolveAsync(dbContext, userId, cancellationToken)
                .ConfigureAwait(false);
        int viewerUserIntIdForQuery = viewerIntId ?? 0;

        var proposals = dbContext.Proposals.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            string term = query.Search.Trim();
            proposals = proposals.Where(d =>
                EF.Functions.ILike(d.Title, $"%{term}%") ||
                EF.Functions.ILike(d.Description, $"%{term}%"));
        }

        proposals = ApplySort(proposals, query.SortBy, query.SortDir);

        long total = await proposals.LongCountAsync(cancellationToken).ConfigureAwait(false);

        var items = await proposals
            .Skip(PaginationExtensions.GetOffset(page, size))
            .Take(size)
            .Select(d => new ProposalDto(
                d.Id,
                d.Title,
                d.Description,
                d.IsOpen,
                dbContext.ProposalVotes.Count(v => v.ProposalId == d.Id),
                viewerUserIntIdForQuery != 0 &&
                    dbContext.ProposalVotes.Any(v => v.ProposalId == d.Id && v.UserIntId == viewerUserIntIdForQuery),
                d.CreatedAtUtc))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return new PagedResponse<ProposalDto>
        {
            Items = items,
            PageNumber = page,
            PageSize = size,
            TotalCount = total,
            TotalPages = (int)Math.Ceiling(total / (double)size),
        };
    }

    private IQueryable<Domain.Proposal> ApplySort(
        IQueryable<Domain.Proposal> proposals,
        string? sortBy,
        string? sortDir)
    {
        bool desc = sortBy is null || string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase);

        return (sortBy?.ToUpperInvariant()) switch
        {
            "VOTES" => desc
                ? proposals.OrderByDescending(d => dbContext.ProposalVotes.Count(v => v.ProposalId == d.Id))
                : proposals.OrderBy(d => dbContext.ProposalVotes.Count(v => v.ProposalId == d.Id)),
            "TITLE" => desc
                ? proposals.OrderByDescending(d => d.Title)
                : proposals.OrderBy(d => d.Title),
            _ => desc
                ? proposals.OrderByDescending(d => d.CreatedAtUtc)
                : proposals.OrderBy(d => d.CreatedAtUtc),
        };
    }
}
