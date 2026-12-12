using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Candidates;

namespace FSH.Modules.Civic.Features.v1.Candidates.DeleteAdminCandidateSentiment;

public sealed class DeleteAdminCandidateSentimentCommandValidator
    : AbstractValidator<DeleteAdminCandidateSentimentCommand>
{
    public DeleteAdminCandidateSentimentCommandValidator()
    {
        RuleFor(x => x.SentimentId).NotEmpty();
    }
}
