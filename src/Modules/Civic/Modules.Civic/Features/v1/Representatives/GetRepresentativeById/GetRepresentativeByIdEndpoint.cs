using FSH.Modules.Civic.Contracts.v1.Representatives;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Representatives.GetRepresentativeById;

/// <summary>Public candidate profile lookup.</summary>
public static class GetRepresentativeByIdEndpoint
{
    internal static RouteHandlerBuilder MapGetRepresentativeByIdEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/representatives/{representativeId:guid}",
                (Guid representativeId, IMediator mediator, CancellationToken ct) =>
                    mediator.Send(new GetRepresentativeByIdQuery(representativeId), ct))
            .WithName("GetRepresentativeById")
            .WithSummary("Get one candidate profile (public)")
            .AllowAnonymous();
    }
}
