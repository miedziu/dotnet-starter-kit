using FluentValidation;
using FSH.Modules.Civic.Contracts.v1.Profiles;

namespace FSH.Modules.Civic.Features.v1.Profiles.SetVoteVisibilityDefaults;

public sealed class SetVoteVisibilityDefaultsCommandValidator
    : AbstractValidator<SetVoteVisibilityDefaultsCommand>
{
    public SetVoteVisibilityDefaultsCommandValidator()
    {
        // Both flags are plain booleans; presence is guaranteed by the record shape.
    }
}
