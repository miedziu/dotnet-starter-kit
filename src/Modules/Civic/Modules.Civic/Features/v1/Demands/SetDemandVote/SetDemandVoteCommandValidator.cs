using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Demands;

namespace FSH.Modules.Civic.Features.v1.Demands.SetDemandVote;

public sealed class SetDemandVoteCommandValidator : AbstractValidator<SetDemandVoteCommand>
{
    public SetDemandVoteCommandValidator()
    {
        RuleFor(x => x.DemandId).NotEmpty();
    }
}
