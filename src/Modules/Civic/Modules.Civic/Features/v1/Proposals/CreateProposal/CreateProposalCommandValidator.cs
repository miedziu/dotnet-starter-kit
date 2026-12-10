using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Proposals;

namespace FSH.Modules.Civic.Features.v1.Proposals.CreateProposal;

public sealed class CreateProposalCommandValidator : AbstractValidator<CreateProposalCommand>
{
    public CreateProposalCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.ScopeLevel).NotEmpty().MaximumLength(20);
        RuleFor(x => x.ScopeId).GreaterThan(0);
        RuleFor(x => x.ProposalType)
            .Must(t => string.Equals(t, "Perpetual", StringComparison.OrdinalIgnoreCase)
                || string.Equals(t, "Dated", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Proposal type must be Perpetual or Dated.");
        RuleFor(x => x.EndDateUtc)
            .NotNull()
            .GreaterThan(DateTime.UtcNow)
            .When(x => string.Equals(x.ProposalType, "Dated", StringComparison.OrdinalIgnoreCase));
    }
}
