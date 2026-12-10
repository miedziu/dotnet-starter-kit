using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Proposals;

namespace FSH.Modules.Civic.Features.v1.Proposals.ReopenProposal;

public sealed class ReopenProposalCommandValidator : AbstractValidator<ReopenProposalCommand>
{
    public ReopenProposalCommandValidator()
    {
        RuleFor(x => x.ProposalId).NotEmpty();
    }
}
