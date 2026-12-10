using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Proposals;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Proposals.ReopenProposal;

/// <summary>Admin override reopen (endpoint permission-gated to Admins via Proposals.Manage).</summary>
public sealed class ReopenProposalCommandHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser)
    : ICommandHandler<ReopenProposalCommand, ProposalDto>
{
    public async ValueTask<ProposalDto> Handle(
        ReopenProposalCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        Proposal proposal = await dbContext.Proposals
            .FirstOrDefaultAsync(p => p.Id == command.ProposalId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Proposal {command.ProposalId} not found.");

        proposal.Reopen();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        CivicUserProfile? viewer = await ProposalModeration
            .LoadViewerAsync(dbContext, currentUser, tracked: false, cancellationToken)
            .ConfigureAwait(false);
        return await ProposalDtoFactory
            .ToDtoAsync(dbContext, proposal, viewer, isAdmin: true, cancellationToken)
            .ConfigureAwait(false);
    }
}
