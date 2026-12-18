using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Registration;

namespace FSH.Modules.Civic.Features.v1.Registration.SetRegistrationTerritory;

public sealed class SetRegistrationTerritoryCommandValidator : AbstractValidator<SetRegistrationTerritoryCommand>
{
    public SetRegistrationTerritoryCommandValidator()
    {
        RuleFor(x => x.RegistrationToken).NotEmpty().MaximumLength(128);
        RuleFor(x => x.VoivodeshipCode).GreaterThan(0);
        RuleFor(x => x.DistrictCode).GreaterThan(0);
        RuleFor(x => x.CommuneCode).GreaterThan(0).When(x => x.CommuneCode.HasValue);
        RuleFor(x => x.CityCode).GreaterThan(0).When(x => x.CityCode.HasValue);
    }
}
