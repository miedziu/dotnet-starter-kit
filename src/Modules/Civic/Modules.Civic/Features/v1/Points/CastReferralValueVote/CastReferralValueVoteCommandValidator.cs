using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Points;
using FSH.Modules.Civic.Domain;

namespace FSH.Modules.Civic.Features.v1.Points.CastReferralValueVote;

public sealed class CastReferralValueVoteCommandValidator : AbstractValidator<CastReferralValueVoteCommand>
{
    public CastReferralValueVoteCommandValidator()
    {
        RuleFor(x => x.Value).InclusiveBetween(ReferralPointVote.MinimumValue, ReferralPointVote.MaximumValue);
    }
}
