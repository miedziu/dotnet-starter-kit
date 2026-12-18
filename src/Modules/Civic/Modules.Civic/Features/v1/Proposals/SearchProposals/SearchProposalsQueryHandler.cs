using System.Net;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Proposals;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Mediator;
using Microsoft.EntityFrameworkCore;
using FSH.Modules.Civic.Features.v1.Profiles;

namespace FSH.Modules.Civic.Features.v1.Proposals.SearchProposals;

public sealed class SearchProposalsQueryHandler(CivicDbContext dbContext, ICurrentUser currentUser, ICivicProfileIntIdResolver profileResolver): IQueryHandler<SearchProposalsQuery, PagedResponse<ProposalDto>>
{
    public async ValueTask<PagedResponse<ProposalDto>> Handle(
        SearchProposalsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        int page = query.PageNumber < 1 ? 1 : query.PageNumber;
        int size = query.PageSize is < 1 or > 100 ? 20 : query.PageSize;

        CivicUserProfile? viewerProfile = await ProposalModeration
            .LoadViewerAsync(dbContext, profileResolver, currentUser, tracked: false, cancellationToken)
            .ConfigureAwait(false);

        // Only Published proposals are listed publicly; Pending ones live in
        // the approval queue endpoint.
        var proposals = dbContext.Proposals
            .AsNoTracking()
            .Where(d => d.IsPublished);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            string pattern = LikePattern.ContainsPattern(query.Search.Trim());
            proposals = proposals.Where(d =>
                EF.Functions.ILike(d.Title, pattern) ||
                EF.Functions.ILike(d.Description, pattern) ||
                EF.Functions.ILike(d.BodyMarkdown ?? string.Empty, pattern));
        }

        if (!string.IsNullOrWhiteSpace(query.ScopeLevel))
        {
            ProposalScopeLevel level;
            try
            {
                level = ProposalScope.ParseLevel(query.ScopeLevel);
            }
            catch (ArgumentException)
            {
                throw new CustomException($"Nieprawidłowy poziom zakresu propozycji: '{query.ScopeLevel}'.", (IEnumerable<string>?)null, HttpStatusCode.BadRequest);
            }

            proposals = query.ScopeId is { } scopeId
                ? proposals.Where(d => d.ScopeLevel == level && d.ScopeId == scopeId)
                : proposals.Where(d => d.ScopeLevel == level);
        }

        if (string.Equals(query.ScopeMode, "Mine", StringComparison.OrdinalIgnoreCase)
            && viewerProfile is not null)
        {
            int? voivodeshipCode = viewerProfile.VoivodeshipCode;
            int? districtCode = viewerProfile.DistrictCode;
            int? communeCode = viewerProfile.CommuneCode;
            int? cityCode = viewerProfile.CityCode;
            proposals = proposals.Where(d =>
                (d.ScopeLevel == ProposalScopeLevel.Country && d.ScopeId == Country.PolandId)
                || (d.ScopeLevel == ProposalScopeLevel.Voivodeship && d.ScopeId == voivodeshipCode)
                || (d.ScopeLevel == ProposalScopeLevel.District && d.ScopeId == districtCode)
                || (d.ScopeLevel == ProposalScopeLevel.Commune && d.ScopeId == communeCode)
                || (d.ScopeLevel == ProposalScopeLevel.City && d.ScopeId == cityCode));
        }

        if (!string.IsNullOrWhiteSpace(query.Tag))
        {
            string tag = Tag.Normalize(query.Tag);
            proposals = proposals.Where(d => dbContext.ProposalTags.Any(pt =>
                pt.ProposalId == d.Id
                && dbContext.Tags.Any(t => t.Id == pt.TagId && t.Name == tag)));
        }

        proposals = ApplySort(proposals, query.SortBy, query.SortDir);

        long total = await proposals.LongCountAsync(cancellationToken).ConfigureAwait(false);
        List<Proposal> rows = await proposals
            .Skip(PaginationExtensions.GetOffset(page, size))
            .Take(size)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        IReadOnlyList<ProposalDto> items = await ProposalDtoFactory
            .ToDtoListAsync(
                dbContext,
                rows,
                viewerProfile,
                ProposalDtoFactory.IsAdmin(currentUser),
                cancellationToken)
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

    private IQueryable<Proposal> ApplySort(
        IQueryable<Proposal> proposals,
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
