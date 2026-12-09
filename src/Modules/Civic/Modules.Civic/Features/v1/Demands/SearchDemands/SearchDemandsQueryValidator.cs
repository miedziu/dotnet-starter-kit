using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Demands;

namespace FSH.Modules.Civic.Features.v1.Demands.SearchDemands;

public sealed class SearchDemandsQueryValidator : AbstractValidator<SearchDemandsQuery>
{
    public SearchDemandsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.Search).MaximumLength(200);
    }
}
