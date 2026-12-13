using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Registration;

namespace FSH.Modules.Civic.Features.v1.Registration.StartRegistration;

public sealed class StartRegistrationCommandValidator : AbstractValidator<StartRegistrationCommand>
{
    public StartRegistrationCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).MaximumLength(128);
        RuleFor(x => x.ConfirmPassword).Equal(x => x.Password)
            .WithMessage("Passwords do not match.");
        RuleFor(x => x.TermsAccepted)
            .Equal(true)
            .WithMessage("Musisz zaakceptować regulamin, aby założyć konto.");
        RuleFor(x => x.PrivacyAccepted)
            .Equal(true)
            .WithMessage("Musisz zaakceptować politykę prywatności, aby założyć konto.");
        RuleFor(x => x.DocumentsIpAddress).MaximumLength(64);
        RuleFor(x => x.PhoneNumber).MaximumLength(32);
        RuleForEach(x => x.ReferralUserNames).MaximumLength(50);
        RuleFor(x => x.Origin).NotEmpty().MaximumLength(512);
    }
}
