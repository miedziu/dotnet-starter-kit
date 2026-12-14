using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Proposals;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Mediator;
using Microsoft.EntityFrameworkCore;
using FSH.Modules.Civic.Features.v1.Profiles;

namespace FSH.Modules.Civic.Features.v1.Proposals.GetProposalById;

public sealed class GetProposalByIdQueryHandler(CivicDbContext dbContext, ICurrentUser currentUser, ICivicProfileIntIdResolver profileResolver): IQueryHandler<GetProposalByIdQuery, ProposalDto>
{
    public async ValueTask<ProposalDto> Handle(
        GetProposalByIdQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        Proposal proposal = await dbContext.Proposals
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == query.ProposalId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Nie znaleziono propozycji {query.ProposalId}.");

        CivicUserProfile? viewerProfile = await ProposalModeration
            .LoadViewerAsync(dbContext, profileResolver, currentUser, tracked: false, cancellationToken)
            .ConfigureAwait(false);
        bool isAdmin = ProposalDtoFactory.IsAdmin(currentUser);

        if (!proposal.IsPublished && !CanViewPending(proposal, viewerProfile, isAdmin))
        {
            // Pending proposals are invisible outside creator/approvers.
            throw new NotFoundException($"Nie znaleziono propozycji {query.ProposalId}.");
        }

        return await ProposalDtoFactory
            .ToDtoAsync(dbContext, proposal, viewerProfile, isAdmin, cancellationToken)
            .ConfigureAwait(false);
    }

    private static bool CanViewPending(Proposal proposal, CivicUserProfile? viewer, bool isAdmin)
    {
        if (isAdmin || ProposalModeration.IsModerator(viewer))
        {
            return true;
        }

        if (viewer is null)
        {
            return false;
        }

        return proposal.AuthorUserIntId == viewer.Id
            || (proposal.AuthorUserIntId != viewer.Id && ProposalScope.Includes(proposal, viewer));
    }
}
