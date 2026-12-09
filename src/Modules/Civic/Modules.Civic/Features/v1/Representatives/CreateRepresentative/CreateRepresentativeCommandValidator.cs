using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Representatives;

namespace FSH.Modules.Civic.Features.v1.Representatives.CreateRepresentative;

public sealed class CreateRepresentativeCommandValidator : AbstractValidator<CreateRepresentativeCommand>
{
    public CreateRepresentativeCommandValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(160);
        RuleFor(x => x.ElectoralDistrictId).NotEmpty();
        RuleFor(x => x.Party).MaximumLength(160);
        RuleFor(x => x.Bio).MaximumLength(2000);
        RuleFor(x => x.PhotoUrl).MaximumLength(512);
        RuleFor(x => x.Email).EmailAddress().MaximumLength(256)
            .When(x => !string.IsNullOrWhiteSpace(x.Email));
    }
}
