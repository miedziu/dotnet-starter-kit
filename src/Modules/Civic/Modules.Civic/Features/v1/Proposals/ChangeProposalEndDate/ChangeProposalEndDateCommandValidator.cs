using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Proposals;

namespace FSH.Modules.Civic.Features.v1.Proposals.ChangeProposalEndDate;

public sealed class ChangeProposalEndDateCommandValidator : AbstractValidator<ChangeProposalEndDateCommand>
{
    public ChangeProposalEndDateCommandValidator()
    {
        RuleFor(x => x.ProposalId).NotEmpty();
        RuleFor(x => x.EndDateUtc).NotEmpty();
    }
}
