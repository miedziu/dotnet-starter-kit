using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Persistence.Context;
using FSH.Framework.Shared.Multitenancy;
using FSH.Framework.Shared.Persistence;
using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace FSH.Modules.Civic.Data;

/// <summary>
/// Civic module persistence. Every entity here is platform-wide (territories,
/// candidates, proposals, profiles, points) and opts out of tenant isolation with
/// <c>IGlobalEntity</c>, so the context carries no TenantId column and no tenant
/// query filter.
/// </summary>
public sealed class CivicDbContext : BaseDbContext
{
    public const string Schema = "civic";

    public CivicDbContext(
        IMultiTenantContextAccessor<AppTenantInfo> multiTenantContextAccessor,
        DbContextOptions<CivicDbContext> options,
        IOptions<DatabaseOptions> settings,
        IHostEnvironment environment) : base(multiTenantContextAccessor, options, settings, environment) { }

    public DbSet<ElectoralDistrict> ElectoralDistricts => Set<ElectoralDistrict>();

    public DbSet<Voivodeship> Voivodeships => Set<Voivodeship>();

    public DbSet<District> Districts => Set<District>();

    public DbSet<Commune> Communes => Set<Commune>();

    public DbSet<City> Cities => Set<City>();

    public DbSet<Country> Countries => Set<Country>();

    public DbSet<Candidate> Candidates => Set<Candidate>();

    public DbSet<Proposal> Proposals => Set<Proposal>();

    public DbSet<ProposalVote> ProposalVotes => Set<ProposalVote>();

    public DbSet<ProposalApproval> ProposalApprovals => Set<ProposalApproval>();

    public DbSet<CivicUserProfile> UserProfiles => Set<CivicUserProfile>();

    public DbSet<CivicReferral> Referrals => Set<CivicReferral>();

    public DbSet<ReferralPointVote> ReferralPointVotes => Set<ReferralPointVote>();

    public DbSet<CivicSetting> CivicSettings => Set<CivicSetting>();

    public DbSet<CandidateVote> CandidateVotes => Set<CandidateVote>();

    public DbSet<Tag> Tags => Set<Tag>();

    public DbSet<ProposalTag> ProposalTags => Set<ProposalTag>();

    public DbSet<CandidateTag> CandidateTags => Set<CandidateTag>();

    public DbSet<CandidateSentimentVote> CandidateSentimentVotes => Set<CandidateSentimentVote>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CivicDbContext).Assembly);

        // base runs LAST so the auto-apply sees fully-configured entities.
        base.OnModelCreating(modelBuilder);
    }
}
