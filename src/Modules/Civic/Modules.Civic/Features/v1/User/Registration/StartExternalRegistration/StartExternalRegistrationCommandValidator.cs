using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Registration;

namespace FSH.Modules.Civic.Features.v1.Registration.StartExternalRegistration;

public sealed class StartExternalRegistrationCommandValidator : AbstractValidator<StartExternalRegistrationCommand>
{
    public StartExternalRegistrationCommandValidator()
    {
        RuleFor(x => x.TermsAndPrivacyAccepted)
            .Equal(true)
            .WithMessage("Musisz zaakceptować regulamin i politykę prywatności, aby założyć konto.");
    }
}
