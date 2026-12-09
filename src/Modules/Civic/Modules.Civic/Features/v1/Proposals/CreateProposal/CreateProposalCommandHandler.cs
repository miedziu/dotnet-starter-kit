using FSH.Modules.Civic.Contracts.v1.Proposals;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Mediator;

namespace FSH.Modules.Civic.Features.v1.Proposals.CreateProposal;

public sealed class CreateProposalCommandHandler(CivicDbContext dbContext)
    : ICommandHandler<CreateProposalCommand, Guid>
{
    public async ValueTask<Guid> Handle(
        CreateProposalCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var proposal = Proposal.Publish(command.Title, command.Description);
        dbContext.Proposals.Add(proposal);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return proposal.Id;
    }
}
