using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Profiles;

namespace FSH.Modules.Civic.Features.v1.Profiles.ExportMyData;

public sealed class ExportMyDataCommandValidator : AbstractValidator<ExportMyDataCommand>
{
    public ExportMyDataCommandValidator()
    {
        RuleFor(x => x.Password).NotEmpty().MaximumLength(128);
    }
}
