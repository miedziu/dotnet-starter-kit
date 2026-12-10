using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Profiles;
using FSH.Modules.Civic.Domain;

namespace FSH.Modules.Civic.Features.v1.Profiles.SetReputation;

public sealed class SetReputationCommandValidator : AbstractValidator<SetReputationCommand>
{
    public SetReputationCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Value).InclusiveBetween(CivicUserProfile.MinimumReputation, CivicUserProfile.MaximumReputation);
    }
}
