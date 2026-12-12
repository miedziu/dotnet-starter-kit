using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Candidates;

namespace FSH.Modules.Civic.Features.v1.Candidates.WithdrawCandidateSentiment;

public sealed class WithdrawCandidateSentimentCommandValidator
    : AbstractValidator<WithdrawCandidateSentimentCommand>
{
    public WithdrawCandidateSentimentCommandValidator()
    {
        RuleFor(x => x.CandidateId).NotEmpty();
    }
}
