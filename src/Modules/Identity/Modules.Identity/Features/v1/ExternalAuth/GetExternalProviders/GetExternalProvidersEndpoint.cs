using FSH.Modules.Identity.Contracts.DTOs;
using FSH.Modules.Identity.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Identity.Features.v1.ExternalAuth.GetExternalProviders;

/// <summary>Configured external providers, for rendering sign-in buttons.</summary>
public static class GetExternalProvidersEndpoint
{
    public static RouteHandlerBuilder MapGetExternalProvidersEndpoint(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        return endpoints.MapGet("/auth/providers",
                (ExternalAuthService externalAuth) =>
                    Results.Ok(externalAuth.GetConfiguredProviders()))
            .WithName("GetExternalProviders")
            .WithSummary("List configured external sign-in providers")
            .AllowAnonymous()
            .Produces<IReadOnlyList<ExternalProviderDto>>(StatusCodes.Status200OK);
    }
}
