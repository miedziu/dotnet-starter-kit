using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Demands;

namespace FSH.Modules.Civic.Features.v1.Demands.CreateDemand;

public sealed class CreateDemandCommandValidator : AbstractValidator<CreateDemandCommand>
{
    public CreateDemandCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(4000);
    }
}
