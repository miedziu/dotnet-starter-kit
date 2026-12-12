using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Candidates;
using FSH.Modules.Civic.Domain;

namespace FSH.Modules.Civic.Features.v1.Candidates.UpdateAdminCandidateSentimentNote;

public sealed class UpdateAdminCandidateSentimentNoteCommandValidator
    : AbstractValidator<UpdateAdminCandidateSentimentNoteCommand>
{
    public UpdateAdminCandidateSentimentNoteCommandValidator()
    {
        RuleFor(x => x.SentimentId).NotEmpty();
        RuleFor(x => x.Note).MaximumLength(CandidateSentimentVote.MaxNoteLength);
    }
}
