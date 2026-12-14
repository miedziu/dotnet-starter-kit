using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.v1.Proposals;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Proposals.HardDeleteProposal;

/// <summary>
/// Admin hard-delete (endpoint permission-gated via Proposals.Manage):
/// permanently purges the proposal and its vote/approval records, costing a
/// human author -10 reputation. Already-fired queue penalties stay;
/// Admin/system proposals have no author to penalise.
/// </summary>
public sealed class HardDeleteProposalCommandHandler(CivicDbContext dbContext)
    : ICommandHandler<HardDeleteProposalCommand, Unit>
{
    public async ValueTask<Unit> Handle(
        HardDeleteProposalCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        Proposal proposal = await dbContext.Proposals
            .AsNoTracking()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.Id == command.ProposalId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Nie znaleziono propozycji {command.ProposalId}.");

        await dbContext.ProposalApprovals
            .Where(a => a.ProposalId == command.ProposalId)
            .ExecuteDeleteAsync(cancellationToken)
            .ConfigureAwait(false);
        await dbContext.ProposalVotes
            .Where(v => v.ProposalId == command.ProposalId)
            .ExecuteDeleteAsync(cancellationToken)
            .ConfigureAwait(false);
        await dbContext.ProposalTags
            .Where(pt => pt.ProposalId == command.ProposalId)
            .ExecuteDeleteAsync(cancellationToken)
            .ConfigureAwait(false);
        await dbContext.Proposals
            .IgnoreQueryFilters()
            .Where(p => p.Id == command.ProposalId)
            .ExecuteDeleteAsync(cancellationToken)
            .ConfigureAwait(false);

        if (proposal.AuthorUserIntId is { } authorIntId)
        {
            CivicUserProfile? author = await dbContext.UserProfiles
                .FirstOrDefaultAsync(p => p.Id == authorIntId, cancellationToken)
                .ConfigureAwait(false);
            author?.AdjustReputation(-10);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return default;
    }
}
