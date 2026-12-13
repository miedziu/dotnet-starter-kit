using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Profiles;

namespace FSH.Modules.Civic.Features.v1.Profiles.RequestAccountErasure;

public sealed class RequestAccountErasureCommandValidator : AbstractValidator<RequestAccountErasureCommand>
{
    public RequestAccountErasureCommandValidator()
    {
        RuleFor(x => x.Password).NotEmpty().MaximumLength(128);
        RuleFor(x => x.ConfirmDeletion)
            .Equal(true)
            .WithMessage("Potwierdź, że chcesz usunąć konto.");
        RuleFor(x => x.ConfirmVotesDeleted)
            .Equal(true)
            .WithMessage("Potwierdź, że rozumiesz, iż Twoje głosy zostaną usunięte.");
        RuleFor(x => x.ConfirmIrreversible)
            .Equal(true)
            .WithMessage("Potwierdź, że operacja jest nieodwracalna po upływie okresu karencji.");
    }
}
