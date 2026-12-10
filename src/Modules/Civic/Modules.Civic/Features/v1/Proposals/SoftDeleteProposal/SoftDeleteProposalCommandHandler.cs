using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Proposals;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Proposals.SoftDeleteProposal;

/// <summary>
/// Moderator-or-Admin soft-delete: hides the proposal and uncounts its votes
/// with no author penalty (fired queue penalties stay). Reversible via restore.
/// </summary>
public sealed class SoftDeleteProposalCommandHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser)
    : ICommandHandler<SoftDeleteProposalCommand, ProposalDto>
{
    public async ValueTask<ProposalDto> Handle(
        SoftDeleteProposalCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        Proposal proposal = await dbContext.Proposals
            .FirstOrDefaultAsync(p => p.Id == command.ProposalId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Proposal {command.ProposalId} not found.");

        CivicUserProfile? viewer = await ProposalModeration
            .LoadViewerAsync(dbContext, currentUser, tracked: false, cancellationToken)
            .ConfigureAwait(false);
        bool isAdmin = ProposalDtoFactory.IsAdmin(currentUser);

        if (!isAdmin && !ProposalModeration.IsModerator(viewer))
        {
            throw new ForbiddenException("Only moderators and admins can delete proposals.");
        }

        dbContext.Proposals.Remove(proposal);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return await ProposalDtoFactory
            .ToDtoAsync(dbContext, proposal, viewer, isAdmin, cancellationToken)
            .ConfigureAwait(false);
    }
}
