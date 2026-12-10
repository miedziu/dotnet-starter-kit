using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Candidates;

namespace FSH.Modules.Civic.Features.v1.Candidates.CastCandidateVote;

public sealed class CastCandidateVoteCommandValidator : AbstractValidator<CastCandidateVoteCommand>
{
    public CastCandidateVoteCommandValidator()
    {
        RuleFor(x => x.CandidateId).NotEmpty();
    }
}
