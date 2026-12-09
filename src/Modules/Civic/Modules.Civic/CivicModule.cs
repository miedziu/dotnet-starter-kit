using Asp.Versioning;
using FSH.Framework.Persistence;
using FSH.Framework.Shared.Constants;
using FSH.Framework.Web.Modules;
using FSH.Modules.Civic.Contracts.Authorization;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Features.v1.Districts.GetDistrictById;
using FSH.Modules.Civic.Features.v1.Districts.GetDistricts;
using FSH.Modules.Civic.Features.v1.Demands.CreateDemand;
using FSH.Modules.Civic.Features.v1.Demands.GetDemandById;
using FSH.Modules.Civic.Features.v1.Demands.SearchDemands;
using FSH.Modules.Civic.Features.v1.Demands.SetDemandVote;
using FSH.Modules.Civic.Features.v1.Representatives.CreateRepresentative;
using FSH.Modules.Civic.Features.v1.Representatives.GetRepresentativeById;
using FSH.Modules.Civic.Features.v1.Representatives.SearchRepresentatives;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;

[assembly: FshModule(typeof(FSH.Modules.Civic.CivicModule), 700)]

namespace FSH.Modules.Civic;

/// <summary>
/// Civic module - electoral districts, candidate profiles and (next slice)
/// demands and voting. All of its data is platform-wide, so the module
/// registers no tenant-scoped entities.
/// </summary>
public sealed class CivicModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        PermissionConstants.Register(CivicPermissions.All);

        builder.Services.AddHeroDbContext<CivicDbContext>();
        builder.Services.AddScoped<IDbInitializer, CivicDbInitializer>();

        builder.Services.AddHealthChecks()
            .AddDbContextCheck<CivicDbContext>(
                name: "db:civic",
                failureStatus: HealthStatus.Unhealthy);
    }

    public void ConfigureMiddleware(IApplicationBuilder app)
    {
        // No custom middleware.
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var versionSet = endpoints.NewApiVersionSet()
            .HasApiVersion(new ApiVersion(1))
            .ReportApiVersions()
            .Build();

        // Deliberately NOT RequireAuthorization() at the group level: browsing
        // districts and candidate profiles is public. The write endpoint gates
        // itself with RequirePermission, which also implies authentication.
        var group = endpoints
            .MapGroup("api/v{version:apiVersion}/civic")
            .WithTags("Civic")
            .WithApiVersionSet(versionSet);

        // Literal routes before the {id:guid} catch-alls.
        group.MapGetDistrictsEndpoint();
        group.MapSearchRepresentativesEndpoint();
        group.MapCreateRepresentativeEndpoint();
        group.MapSearchDemandsEndpoint();
        group.MapCreateDemandEndpoint();
        group.MapSetDemandVoteEndpoint();
        group.MapGetDistrictByIdEndpoint();
        group.MapGetRepresentativeByIdEndpoint();
        group.MapGetDemandByIdEndpoint();
    }
}
