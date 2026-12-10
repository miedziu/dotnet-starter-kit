using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Proposals;

namespace FSH.Modules.Civic.Features.v1.Proposals.ListPendingProposals;

public sealed class ListPendingProposalsQueryValidator : AbstractValidator<ListPendingProposalsQuery>
{
    public ListPendingProposalsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThan(0);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}
