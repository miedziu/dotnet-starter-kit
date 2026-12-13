using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Profiles;

namespace FSH.Modules.Civic.Features.v1.Profiles.CancelAccountErasure;

public sealed class CancelAccountErasureCommandValidator : AbstractValidator<CancelAccountErasureCommand>
{
    public CancelAccountErasureCommandValidator()
    {
        // No payload: cancelling only needs the caller's own pending request.
    }
}
