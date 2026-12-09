using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Representatives;

namespace FSH.Modules.Civic.Features.v1.Representatives.SearchRepresentatives;

public sealed class SearchRepresentativesQueryValidator : AbstractValidator<SearchRepresentativesQuery>
{
    public SearchRepresentativesQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.Search).MaximumLength(160);
    }
}
