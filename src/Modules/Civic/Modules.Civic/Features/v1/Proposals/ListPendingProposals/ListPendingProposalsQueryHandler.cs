using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Proposals;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Profiles;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Proposals.ListPendingProposals;

/// <summary>
/// The caller's approval queue: their own Pending proposals plus, for
/// Registered users, Pending proposals in their Territory scope written by
/// others. Moderators and Admins see the whole queue.
/// </summary>
public sealed class ListPendingProposalsQueryHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    ICivicProfileIntIdResolver profileResolver): IQueryHandler<ListPendingProposalsQuery, PagedResponse<ProposalDto>>
{
    public async ValueTask<PagedResponse<ProposalDto>> Handle(
        ListPendingProposalsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        int page = query.PageNumber < 1 ? 1 : query.PageNumber;
        int size = query.PageSize is < 1 or > 100 ? 20 : query.PageSize;

        if (!currentUser.IsAuthenticated())
        {
            throw new UnauthorizedException("Wyświetlanie propozycji oczekujących wymaga zalogowanego konta.");
        }

        CivicUserProfile? viewer = await ProposalModeration
            .LoadViewerAsync(dbContext, profileResolver, currentUser, tracked: false, cancellationToken)
            .ConfigureAwait(false);
        bool isAdmin = ProposalDtoFactory.IsAdmin(currentUser);
        bool isModerator = ProposalModeration.IsModerator(viewer);

        var proposals = dbContext.Proposals
            .AsNoTracking()
            .Where(p => !p.IsPublished);

        if (!isAdmin && !isModerator)
        {
            if (viewer is null)
            {
                return Empty(page, size);
            }

            int viewerIntId = viewer.Id;
            int voivodeshipCode = viewer.VoivodeshipCode ?? -1;
            int districtCode = viewer.DistrictCode ?? -1;
            int communeCode = viewer.CommuneCode ?? -1;
            int cityCode = viewer.CityCode ?? -1;

            proposals = proposals.Where(p =>
                p.AuthorUserIntId == viewerIntId ||
                (p.AuthorUserIntId != viewerIntId &&
                    (p.ScopeLevel == ProposalScopeLevel.Country ||
                        (p.ScopeLevel == ProposalScopeLevel.Voivodeship && p.ScopeId == voivodeshipCode) ||
                        (p.ScopeLevel == ProposalScopeLevel.District && p.ScopeId == districtCode) ||
                        (p.ScopeLevel == ProposalScopeLevel.Commune && p.ScopeId == communeCode) ||
                        (p.ScopeLevel == ProposalScopeLevel.City && p.ScopeId == cityCode))));
        }

        proposals = proposals.OrderByDescending(p => p.CreatedAtUtc);

        long total = await proposals.LongCountAsync(cancellationToken).ConfigureAwait(false);
        List<Proposal> rows = await proposals
            .Skip(PaginationExtensions.GetOffset(page, size))
            .Take(size)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        IReadOnlyList<ProposalDto> items = await ProposalDtoFactory
            .ToDtoListAsync(dbContext, rows, viewer, isAdmin, cancellationToken)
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

    private static PagedResponse<ProposalDto> Empty(int page, int size) => new()
    {
        Items = [],
        PageNumber = page,
        PageSize = size,
        TotalCount = 0,
        TotalPages = 0,
    };
}
