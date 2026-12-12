using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Candidates;

namespace FSH.Modules.Civic.Features.v1.Candidates.SearchCandidates;

public sealed class SearchCandidatesQueryValidator : AbstractValidator<SearchCandidatesQuery>
{
    public SearchCandidatesQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.Search).MaximumLength(160);
        RuleFor(x => x.Tag).MaximumLength(30);
    }
}
