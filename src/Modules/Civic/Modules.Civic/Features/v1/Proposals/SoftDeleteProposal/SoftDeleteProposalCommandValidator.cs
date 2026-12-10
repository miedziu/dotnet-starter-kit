using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Proposals;

namespace FSH.Modules.Civic.Features.v1.Proposals.SoftDeleteProposal;

public sealed class SoftDeleteProposalCommandValidator : AbstractValidator<SoftDeleteProposalCommand>
{
    public SoftDeleteProposalCommandValidator()
    {
        RuleFor(x => x.ProposalId).NotEmpty();
    }
}
