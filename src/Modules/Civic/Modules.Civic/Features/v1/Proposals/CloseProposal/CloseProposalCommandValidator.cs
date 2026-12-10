using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Proposals;

namespace FSH.Modules.Civic.Features.v1.Proposals.CloseProposal;

public sealed class CloseProposalCommandValidator : AbstractValidator<CloseProposalCommand>
{
    public CloseProposalCommandValidator()
    {
        RuleFor(x => x.ProposalId).NotEmpty();
    }
}
