using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Proposals;

namespace FSH.Modules.Civic.Features.v1.Proposals.SetProposalVote;

public sealed class SetProposalVoteCommandValidator : AbstractValidator<SetProposalVoteCommand>
{
    public SetProposalVoteCommandValidator()
    {
        RuleFor(x => x.ProposalId).NotEmpty();
    }
}
