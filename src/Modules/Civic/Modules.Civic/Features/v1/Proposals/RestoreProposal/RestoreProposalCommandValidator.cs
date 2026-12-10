using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Proposals;

namespace FSH.Modules.Civic.Features.v1.Proposals.RestoreProposal;

public sealed class RestoreProposalCommandValidator : AbstractValidator<RestoreProposalCommand>
{
    public RestoreProposalCommandValidator()
    {
        RuleFor(x => x.ProposalId).NotEmpty();
    }
}
