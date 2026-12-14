using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Candidates;

namespace FSH.Modules.Civic.Features.v1.Candidates.UpdateMyCandidate;

public sealed class UpdateMyCandidateCommandValidator : AbstractValidator<UpdateMyCandidateCommand>
{
    public UpdateMyCandidateCommandValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Party).MaximumLength(160);
        RuleFor(x => x.Bio).MaximumLength(2000);
        RuleFor(x => x.BodyMarkdown).MaximumLength(20000);
        RuleFor(x => x.Tags)
            .Must(tags => tags is null || tags.Count <= FSH.Modules.Civic.Domain.Tag.MaxTagsPerEntity)
            .WithMessage("Kandydat może mieć maksymalnie 10 tagów.");
        RuleForEach(x => x.Tags)
            .MaximumLength(FSH.Modules.Civic.Domain.Tag.MaxNameLength)
            .When(x => x.Tags is not null);
        RuleFor(x => x.PhotoUrl).MaximumLength(512);
        RuleFor(x => x.Email).MaximumLength(256).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
    }
}
