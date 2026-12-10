using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Proposals;

namespace FSH.Modules.Civic.Features.v1.Proposals.SetProposalApproval;

public sealed class SetProposalApprovalCommandValidator : AbstractValidator<SetProposalApprovalCommand>
{
    public SetProposalApprovalCommandValidator()
    {
        RuleFor(x => x.ProposalId).NotEmpty();
    }
}
