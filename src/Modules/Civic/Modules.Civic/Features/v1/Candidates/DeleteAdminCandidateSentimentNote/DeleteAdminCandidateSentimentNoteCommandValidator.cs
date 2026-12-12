using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Candidates;

namespace FSH.Modules.Civic.Features.v1.Candidates.DeleteAdminCandidateSentimentNote;

public sealed class DeleteAdminCandidateSentimentNoteCommandValidator
    : AbstractValidator<DeleteAdminCandidateSentimentNoteCommand>
{
    public DeleteAdminCandidateSentimentNoteCommandValidator()
    {
        RuleFor(x => x.SentimentId).NotEmpty();
    }
}
