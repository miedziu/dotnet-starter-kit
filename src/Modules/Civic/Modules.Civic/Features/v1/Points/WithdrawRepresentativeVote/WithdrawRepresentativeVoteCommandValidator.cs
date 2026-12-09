using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Points;

namespace FSH.Modules.Civic.Features.v1.Points.WithdrawRepresentativeVote;

public sealed class WithdrawRepresentativeVoteCommandValidator : AbstractValidator<WithdrawRepresentativeVoteCommand>
{
    // No inputs to validate: the command acts on the caller's own vote.
}
