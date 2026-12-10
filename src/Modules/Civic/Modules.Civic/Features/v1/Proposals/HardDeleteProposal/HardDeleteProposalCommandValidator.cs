using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Proposals;

namespace FSH.Modules.Civic.Features.v1.Proposals.HardDeleteProposal;

public sealed class HardDeleteProposalCommandValidator : AbstractValidator<HardDeleteProposalCommand>
{
    public HardDeleteProposalCommandValidator()
    {
        RuleFor(x => x.ProposalId).NotEmpty();
    }
}
