using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Proposals;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Mediator;
using Microsoft.EntityFrameworkCore;
using FSH.Modules.Civic.Features.v1.Profiles;

namespace FSH.Modules.Civic.Features.v1.Proposals.RestoreProposal;

/// <summary>Moderator-or-Admin restore of a soft-deleted proposal.</summary>
public sealed class RestoreProposalCommandHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    ICivicProfileIntIdResolver profileResolver): ICommandHandler<RestoreProposalCommand, ProposalDto>
{
    public async ValueTask<ProposalDto> Handle(
        RestoreProposalCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        Proposal proposal = await dbContext.Proposals
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.Id == command.ProposalId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Nie znaleziono propozycji {command.ProposalId}.");

        CivicUserProfile? viewer = await ProposalModeration
            .LoadViewerAsync(dbContext, profileResolver, currentUser, tracked: false, cancellationToken)
            .ConfigureAwait(false);
        bool isAdmin = ProposalDtoFactory.IsAdmin(currentUser);

        if (!isAdmin && !ProposalModeration.IsModerator(viewer))
        {
            throw new ForbiddenException("Propozycje mogą przywracać wyłącznie moderatorzy i administratorzy.");
        }

        proposal.Restore();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return await ProposalDtoFactory
            .ToDtoAsync(dbContext, proposal, viewer, isAdmin, cancellationToken)
            .ConfigureAwait(false);
    }
}
