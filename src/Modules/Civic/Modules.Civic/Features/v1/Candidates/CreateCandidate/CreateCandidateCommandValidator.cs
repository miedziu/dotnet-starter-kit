using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Candidates;

namespace FSH.Modules.Civic.Features.v1.Candidates.CreateCandidate;

public sealed class CreateCandidateCommandValidator : AbstractValidator<CreateCandidateCommand>
{
    public CreateCandidateCommandValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Party).MaximumLength(160);
        RuleFor(x => x.Bio).MaximumLength(2000);
        RuleFor(x => x.PhotoUrl).MaximumLength(512);
        RuleFor(x => x.Email).MaximumLength(256).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
    }
}
