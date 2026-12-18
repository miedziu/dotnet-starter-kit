using Asp.Versioning;
using FSH.Framework.Persistence;
using FSH.Framework.Shared.Constants;
using FSH.Framework.Web.Modules;
using FSH.Modules.Civic.Contracts.Authorization;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Features.v1.Candidates.CastCandidateVote;
using FSH.Modules.Civic.Features.v1.Candidates.CreateCandidate;
using FSH.Modules.Civic.Features.v1.Candidates.DeleteMyCandidate;
using FSH.Modules.Civic.Features.v1.Candidates.GetCandidateById;
using FSH.Modules.Civic.Features.v1.Candidates.GetCandidateSupport;
using FSH.Modules.Civic.Features.v1.Candidates.GetMyCandidate;
using FSH.Modules.Civic.Features.v1.Candidates.ReactivateMyCandidate;
using FSH.Modules.Civic.Features.v1.Candidates.SearchCandidates;
using FSH.Modules.Civic.Features.v1.Candidates.UpdateMyCandidate;
using FSH.Modules.Civic.Features.v1.Candidates.WithdrawCandidateVote;
using FSH.Modules.Civic.Features.v1.Candidates.WithdrawMyCandidate;
using FSH.Modules.Civic.Features.v1.Candidates.CastCandidateSentiment;
using FSH.Modules.Civic.Features.v1.Candidates.DeleteAdminCandidateSentiment;
using FSH.Modules.Civic.Features.v1.Candidates.DeleteAdminCandidateSentimentNote;
using FSH.Modules.Civic.Features.v1.Candidates.GetCandidateSentiment;
using FSH.Modules.Civic.Features.v1.Candidates.ListAdminCandidateSentiment;
using FSH.Modules.Civic.Features.v1.Candidates.ListCandidateSentimentNotes;
using FSH.Modules.Civic.Features.v1.Candidates.UpdateAdminCandidateSentimentNote;
using FSH.Modules.Civic.Features.v1.Candidates.WithdrawCandidateSentiment;
using FSH.Modules.Civic.Features.v1.Chats;
using FSH.Modules.Civic.Features.v1.Chats.GetChatMessages;
using FSH.Modules.Civic.Features.v1.Chats.PostChatMessage;
using FSH.Modules.Civic.Features.v1.ElectoralDistricts.GetElectoralDistrictById;
using FSH.Modules.Civic.Features.v1.ElectoralDistricts.GetElectoralDistricts;
using FSH.Modules.Civic.Features.v1.Points.CastReferralValueVote;
using FSH.Modules.Civic.Features.v1.Points.GetMyPoints;
using FSH.Modules.Civic.Features.v1.Profiles;
using FSH.Modules.Civic.Features.v1.Profiles.ChangeTerritory;
using FSH.Modules.Civic.Features.v1.Profiles.GetMyCivicProfile;
using FSH.Modules.Civic.Features.v1.Profiles.GetPublicUserProfile;
using FSH.Modules.Civic.Features.v1.Profiles.SetReputation;
using FSH.Modules.Civic.Features.v1.Profiles.SetVoteVisibilityDefaults;
using FSH.Modules.Civic.Features.v1.Profiles.ExportMyData;
using FSH.Modules.Civic.Features.v1.Profiles.RequestAccountErasure;
using FSH.Modules.Civic.Features.v1.Profiles.CancelAccountErasure;
using Hangfire;
using Hangfire.Common;
using FSH.Modules.Civic.Features.v1.Proposals.ChangeProposalEndDate;
using FSH.Modules.Civic.Features.v1.Proposals.CloseProposal;
using FSH.Modules.Civic.Features.v1.Proposals.CreateProposal;
using FSH.Modules.Civic.Features.v1.Proposals.GetProposalById;
using FSH.Modules.Civic.Features.v1.Proposals.GetProposalPublicVoters;
using FSH.Modules.Civic.Features.v1.Proposals.HardDeleteProposal;
using FSH.Modules.Civic.Features.v1.Proposals.ListPendingProposals;
using FSH.Modules.Civic.Features.v1.Proposals.ReopenProposal;
using FSH.Modules.Civic.Features.v1.Proposals.RestoreProposal;
using FSH.Modules.Civic.Features.v1.Proposals.SearchProposals;
using FSH.Modules.Civic.Features.v1.Proposals.SetProposalApproval;
using FSH.Modules.Civic.Features.v1.Proposals.SetProposalVote;
using FSH.Modules.Civic.Features.v1.Proposals.SoftDeleteProposal;
using FSH.Modules.Civic.Features.v1.Proposals.UpdateProposal;
using FSH.Modules.Civic.Features.v1.Registration.CompleteRegistration;
using FSH.Modules.Civic.Features.v1.Registration.SetRegistrationTerritory;
using FSH.Modules.Civic.Features.v1.Registration.StartExternalRegistration;
using FSH.Modules.Civic.Features.v1.Registration.StartRegistration;
using FSH.Modules.Civic.Features.v1.Territories.GetCitiesByCommune;
using FSH.Modules.Civic.Features.v1.Territories.GetCityByCode;
using FSH.Modules.Civic.Features.v1.Territories.GetCommuneByCode;
using FSH.Modules.Civic.Features.v1.Territories.GetCommunesByDistrict;
using FSH.Modules.Civic.Features.v1.Territories.GetCountries;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;

[assembly: FshModule(typeof(FSH.Modules.Civic.CivicModule), 700)]

namespace FSH.Modules.Civic;

/// <summary>
/// Civic module - one FSH module organised into Location, User, Proposal,
/// Candidate, Points and Chat concerns over a single shared DbContext.
/// All of its data is platform-wide, so the module registers no
/// tenant-scoped entities.
/// </summary>
public sealed class CivicModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        PermissionConstants.Register(CivicPermissions.All);

        builder.Services.AddHeroDbContext<CivicDbContext>();
        builder.Services.AddScoped<IDbInitializer, CivicDbInitializer>();
        builder.Services.AddScoped<ICivicProfileIntIdResolver, CivicProfileIntIdResolver>();
        builder.Services.AddScoped<Features.v1.Candidates.CandidateVoteNotifier>();

        // Chat is process-local: ephemeral rooms stay in memory, powiat/gmina
        // rooms persist to CSV files under Civic:ChatDirectory (ADR-0007).
        builder.Services.AddSingleton<ICivicChatStore>(sp => new InMemoryCivicChatStore(
            sp.GetService<IConfiguration>()?["Civic:ChatDirectory"]
            ?? Path.Combine(sp.GetRequiredService<IHostEnvironment>().ContentRootPath, "data", "chat")));
        builder.Services.AddScoped<CivicChatRoomResolver>();

        builder.Services.AddTransient<Features.v1.Profiles.AccountErasureJob>();
        builder.Services.AddScoped<Features.v1.Profiles.AccountErasureFinalizer>();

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
        // territories, districts, candidates and published proposals is public.
        // Write endpoints gate themselves (permission and/or authorisation plus
        // handler-level Registered-user, scope and reputation checks).
        var group = endpoints
            .MapGroup("api/v{version:apiVersion}/civic")
            .WithTags("Civic")
            .WithApiVersionSet(versionSet);

        // Location concern.
        group.MapGetCountriesEndpoint();
        group.MapGetCommunesByDistrictEndpoint();
        group.MapGetCommuneByCodeEndpoint();
        group.MapGetCitiesByCommuneEndpoint();
        group.MapGetCityByCodeEndpoint();
        group.MapGetElectoralDistrictsEndpoint();
        group.MapGetElectoralDistrictByIdEndpoint();

        // User concern.
        group.MapStartRegistrationEndpoint();
        group.MapStartExternalRegistrationEndpoint();
        group.MapSetRegistrationTerritoryEndpoint();
        group.MapFinalizeRegistrationEndpoint();
        group.MapGetMyCivicProfileEndpoint();
        group.MapGetPublicUserProfileEndpoint();
        group.MapChangeTerritoryEndpoint();
        group.MapSetVoteVisibilityDefaultsEndpoint();
        group.MapSetReputationEndpoint();
        group.MapGetMyDataExportEndpoint();
        group.MapRequestAccountErasureEndpoint();
        group.MapDeleteAccountErasureRequestEndpoint();

        // Proposal concern (literal /pending before {id} catch-alls).
        group.MapSearchProposalsEndpoint();
        group.MapListPendingProposalsEndpoint();
        group.MapCreateProposalEndpoint();
        group.MapGetProposalByIdEndpoint();
        group.MapUpdateProposalEndpoint();
        group.MapSetProposalApprovalEndpoint();
        group.MapChangeProposalEndDateEndpoint();
        group.MapCloseProposalEndpoint();
        group.MapReopenProposalEndpoint();
        group.MapDeleteProposalEndpoint();
        group.MapRestoreProposalEndpoint();
        group.MapDeleteProposalHardEndpoint();
        group.MapSetProposalVoteEndpoint();
        group.MapGetProposalPublicVotersEndpoint();

        // Candidate concern.
        group.MapSearchCandidatesEndpoint();
        group.MapCreateCandidateEndpoint();
        group.MapGetMyCandidateEndpoint();
        group.MapUpdateMyCandidateEndpoint();
        group.MapUpdateMyCandidateWithdrawEndpoint();
        group.MapUpdateMyCandidateReactivateEndpoint();
        group.MapDeleteMyCandidateEndpoint();
        group.MapGetCandidateByIdEndpoint();
        group.MapSetCandidateVoteEndpoint();
        group.MapDeleteCandidateVoteEndpoint();
        group.MapGetCandidateSupportEndpoint();
        group.MapGetCandidateSentimentEndpoint();
        group.MapSetCandidateSentimentEndpoint();
        group.MapDeleteCandidateSentimentEndpoint();
        group.MapListCandidateSentimentNotesEndpoint();
        group.MapListAdminCandidateSentimentEndpoint();
        group.MapUpdateAdminCandidateSentimentNoteEndpoint();
        group.MapDeleteAdminCandidateSentimentNoteEndpoint();
        group.MapDeleteAdminCandidateSentimentEndpoint();

        // Points concern.
        group.MapGetMyPointsEndpoint();
        group.MapSetReferralValueVoteEndpoint();

        // Chat concern.
        group.MapGetChatMessagesEndpoint();
        group.MapSendChatMessageEndpoint();

        // Daily erasure finalisation (ADR-0008): anonymises accounts whose
        // 30-day grace period has elapsed. No-op when nothing is due.
        // Plus the daily referral-average refresh stored in CivicSettings.
        var jobManager = endpoints.ServiceProvider.GetService<Hangfire.IRecurringJobManager>();
        if (jobManager is not null)
        {
            jobManager.AddOrUpdate(
                "civic-account-erasure",
                Job.FromExpression<Features.v1.Profiles.AccountErasureJob>(j => j.RunAsync(CancellationToken.None)),
                "15 3 * * *",
                new RecurringJobOptions { TimeZone = TimeZoneInfo.Utc });
            jobManager.AddOrUpdate(
                "civic-referral-value",
                Job.FromExpression<Features.v1.Points.ReferralValueRecalculationJob>(j => j.RunAsync(CancellationToken.None)),
                "30 3 * * *",
                new RecurringJobOptions { TimeZone = TimeZoneInfo.Utc });
        }
    }
}
