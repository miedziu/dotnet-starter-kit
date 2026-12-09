using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Points;

namespace FSH.Modules.Civic.Features.v1.Points.CastRepresentativeVote;

public sealed class CastRepresentativeVoteCommandValidator : AbstractValidator<CastRepresentativeVoteCommand>
{
    public CastRepresentativeVoteCommandValidator()
    {
        RuleFor(x => x.RepresentativeId).NotEmpty();
    }
}
