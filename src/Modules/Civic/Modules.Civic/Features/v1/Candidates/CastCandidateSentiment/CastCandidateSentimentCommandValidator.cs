using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Candidates;
using FSH.Modules.Civic.Domain;

namespace FSH.Modules.Civic.Features.v1.Candidates.CastCandidateSentiment;

public sealed class CastCandidateSentimentCommandValidator
    : AbstractValidator<CastCandidateSentimentCommand>
{
    public CastCandidateSentimentCommandValidator()
    {
        RuleFor(x => x.CandidateId).NotEmpty();
        RuleFor(x => x.Sentiment).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Note).MaximumLength(CandidateSentimentVote.MaxNoteLength);
    }
}
