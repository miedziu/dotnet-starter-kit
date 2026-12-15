using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Registration;

namespace FSH.Modules.Civic.Features.v1.Registration.StartExternalRegistration;

public sealed class StartExternalRegistrationCommandValidator : AbstractValidator<StartExternalRegistrationCommand>
{
    public StartExternalRegistrationCommandValidator()
    {
        RuleFor(x => x.TermsAccepted)
            .Equal(true)
            .WithMessage("Musisz zaakceptować regulamin, aby założyć konto.");
        RuleFor(x => x.PrivacyAccepted)
            .Equal(true)
            .WithMessage("Musisz zaakceptować politykę prywatności, aby założyć konto.");
    }
}
