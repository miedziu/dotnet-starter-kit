using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Proposals;

namespace FSH.Modules.Civic.Features.v1.Proposals.UpdateProposal;

public sealed class UpdateProposalCommandValidator : AbstractValidator<UpdateProposalCommand>
{
    public UpdateProposalCommandValidator()
    {
        RuleFor(x => x.ProposalId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.BodyMarkdown).MaximumLength(20000);
        RuleFor(x => x.Tags)
            .Must(tags => tags is null || tags.Count <= FSH.Modules.Civic.Domain.Tag.MaxTagsPerEntity)
            .WithMessage("Propozycja może mieć maksymalnie 10 tagów.");
        RuleForEach(x => x.Tags)
            .MaximumLength(FSH.Modules.Civic.Domain.Tag.MaxNameLength)
            .When(x => x.Tags is not null);
    }
}
