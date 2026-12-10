using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Profiles;

namespace FSH.Modules.Civic.Features.v1.Profiles.ChangeTerritory;

public sealed class ChangeTerritoryCommandValidator : AbstractValidator<ChangeTerritoryCommand>
{
    public ChangeTerritoryCommandValidator()
    {
        RuleFor(x => x.VoivodeshipCode).GreaterThan(0);
        RuleFor(x => x.DistrictCode).GreaterThan(0);
        RuleFor(x => x.CommuneCode).GreaterThan(0);
    }
}
