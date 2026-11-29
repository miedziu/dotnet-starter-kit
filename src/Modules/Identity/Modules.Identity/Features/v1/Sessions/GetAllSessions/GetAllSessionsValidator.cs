using FluentValidation;
using FSH.Framework.Core.Localization;
using FSH.Framework.Web.Validation;
using FSH.Modules.Identity.Contracts.v1.Sessions.GetAllSessions;
using Microsoft.Extensions.Localization;

namespace FSH.Modules.Identity.Features.v1.Sessions.GetAllSessions;

public sealed class GetAllSessionsValidator : AbstractValidator<GetAllSessionsQuery>
{
    public GetAllSessionsValidator(IStringLocalizer<SharedResources> localizer)
    {
        Include(new PagedQueryValidator<GetAllSessionsQuery>(localizer));
    }
}