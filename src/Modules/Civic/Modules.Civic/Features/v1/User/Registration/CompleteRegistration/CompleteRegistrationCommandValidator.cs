using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Registration;

namespace FSH.Modules.Civic.Features.v1.Registration.CompleteRegistration;

public sealed class CompleteRegistrationCommandValidator : AbstractValidator<CompleteRegistrationCommand>
{
    public CompleteRegistrationCommandValidator()
    {
        RuleFor(x => x.RegistrationToken).NotEmpty().MaximumLength(128);
        RuleFor(x => x.UserName)
            .NotEmpty()
            .Length(3, 30)
            .Matches("^[a-zA-Z0-9._-]+$")
            .WithMessage("Używaj wyłącznie liter, cyfr, kropki, myślnika lub podkreślenia.");
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.PhoneNumber).MaximumLength(32);
    }
}
