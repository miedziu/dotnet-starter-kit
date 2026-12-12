using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Proposals;

namespace FSH.Modules.Civic.Features.v1.Proposals.SearchProposals;

public sealed class SearchProposalsQueryValidator : AbstractValidator<SearchProposalsQuery>
{
    public SearchProposalsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.Search).MaximumLength(200);
        RuleFor(x => x.ScopeLevel).MaximumLength(20);
        RuleFor(x => x.ScopeId).GreaterThan(0).When(x => x.ScopeId is not null);
        RuleFor(x => x.ScopeMode).MaximumLength(20);
        RuleFor(x => x.Tag).MaximumLength(30);
    }
}
