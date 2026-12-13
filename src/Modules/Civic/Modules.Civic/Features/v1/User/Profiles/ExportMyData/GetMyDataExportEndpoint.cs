using FSH.Modules.Civic.Contracts.v1.Profiles;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Profiles.ExportMyData;

/// <summary>Body for the data export (password step-up).</summary>
public sealed record ExportMyDataRequest(string Password);

/// <summary>Exports the caller's own data as JSON.</summary>
public static class GetMyDataExportEndpoint
{
    internal static RouteHandlerBuilder MapGetMyDataExportEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPost("/profile/me/export-data",
                async (ExportMyDataRequest request, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(new ExportMyDataCommand(request.Password), ct)))
            .WithName("ExportMyData")
            .WithSummary("Export my data (JSON)")
            .RequireAuthorization();
    }
}
