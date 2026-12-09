using Asp.Versioning;
using FSH.Framework.Persistence;
using FSH.Framework.Shared.Constants;
using FSH.Framework.Web.Modules;
using FSH.Modules.Civic.Contracts.Authorization;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Features.v1.Chats;
using FSH.Modules.Civic.Features.v1.Chats.GetChatMessages;
using FSH.Modules.Civic.Features.v1.Chats.PostChatMessage;
using FSH.Modules.Civic.Features.v1.Proposals.CreateProposal;
using FSH.Modules.Civic.Features.v1.Proposals.GetProposalById;
using FSH.Modules.Civic.Features.v1.Proposals.SearchProposals;
using FSH.Modules.Civic.Features.v1.Proposals.SetProposalVote;
using FSH.Modules.Civic.Features.v1.ElectoralDistricts.GetElectoralDistrictById;
using FSH.Modules.Civic.Features.v1.ElectoralDistricts.GetElectoralDistricts;
using FSH.Modules.Civic.Features.v1.Points.CastReferralValueVote;
using FSH.Modules.Civic.Features.v1.Points.CastRepresentativeVote;
using FSH.Modules.Civic.Features.v1.Points.GetMyPoints;
using FSH.Modules.Civic.Features.v1.Points.GetRepresentativeSupport;
using FSH.Modules.Civic.Features.v1.Points.WithdrawRepresentativeVote;
using FSH.Modules.Civic.Features.v1.Profiles.GetMyCivicProfile;
using FSH.Modules.Civic.Features.v1.Registration.CompleteRegistration;
using FSH.Modules.Civic.Features.v1.Registration.SetRegistrationTerritory;
using FSH.Modules.Civic.Features.v1.Registration.StartRegistration;
using FSH.Modules.Civic.Features.v1.Representatives.CreateRepresentative;
using FSH.Modules.Civic.Features.v1.Representatives.GetRepresentativeById;
using FSH.Modules.Civic.Features.v1.Representatives.SearchRepresentatives;
using FSH.Modules.Civic.Features.v1.Territories.GetCommuneByCode;
using FSH.Modules.Civic.Features.v1.Territories.GetCommunesByDistrict;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;

[assembly: FshModule(typeof(FSH.Modules.Civic.CivicModule), 700)]

namespace FSH.Modules.Civic;

/// <summary>
/// Civic module - TERC territories, electoral districts, candidate profiles,
/// proposals, unit chats, registration and points. All of its data is
/// platform-wide, so the module registers no tenant-scoped entities.
/// </summary>
public sealed class CivicModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        PermissionConstants.Register(CivicPermissions.All);

        builder.Services.AddHeroDbContext<CivicDbContext>();
        builder.Services.AddScoped<IDbInitializer, CivicDbInitializer>();

        // Chat is intentionally process-local: a singleton ring buffer per room.
        builder.Services.AddSingleton<ICivicChatStore, InMemoryCivicChatStore>();
        builder.Services.AddScoped<CivicChatRoomResolver>();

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

        // Anonymous-friendly chat hub. Deliberately mapped outside the API
        // version group because SignalR does not participate in API versioning.
        endpoints.MapHub<CivicChatHub>("/api/v1/civic/realtime/chat")
            .AllowAnonymous();

        var versionSet = endpoints.NewApiVersionSet()
            .HasApiVersion(new ApiVersion(1))
            .ReportApiVersions()
            .Build();

        // Deliberately NOT RequireAuthorization() at the group level: browsing
        // territories, districts and candidate profiles is public. The write
        // endpoints gate themselves with RequirePermission, which also implies
        // authentication.
        var group = endpoints
            .MapGroup("api/v{version:apiVersion}/civic")
            .WithTags("Civic")
            .WithApiVersionSet(versionSet);

        // Literal routes before the {id:guid} catch-alls.
        group.MapGetElectoralDistrictsEndpoint();
        group.MapSearchRepresentativesEndpoint();
        group.MapCreateRepresentativeEndpoint();
        group.MapSearchProposalsEndpoint();
        group.MapCreateProposalEndpoint();
        group.MapSetProposalVoteEndpoint();
        group.MapGetElectoralDistrictByIdEndpoint();
        group.MapGetRepresentativeByIdEndpoint();
        group.MapGetProposalByIdEndpoint();

        group.MapGetCommunesByDistrictEndpoint();
        group.MapGetCommuneByCodeEndpoint();

        group.MapStartRegistrationEndpoint();
        group.MapSetRegistrationTerritoryEndpoint();
        group.MapFinalizeRegistrationEndpoint();
        group.MapGetMyCivicProfileEndpoint();

        group.MapGetChatMessagesEndpoint();
        group.MapSendChatMessageEndpoint();

        group.MapGetMyPointsEndpoint();
        group.MapSetReferralValueVoteEndpoint();
        group.MapSetRepresentativeVoteEndpoint();
        group.MapDeleteRepresentativeVoteEndpoint();
        group.MapGetRepresentativeSupportEndpoint();
    }
}
