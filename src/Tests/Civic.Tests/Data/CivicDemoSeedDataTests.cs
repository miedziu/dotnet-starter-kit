using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Shared.Multitenancy;
using FSH.Framework.Shared.Persistence;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Civic.Tests.Data;

public sealed class CivicDemoSeedDataTests
{
    private static readonly int[] VoivodeshipCodes = [2, 4, 6, 8, 10, 12, 14, 16, 18, 20, 22, 24, 26, 28, 30, 32];

    [Fact]
    public async Task SeedAsync_Seeds_Seven_Candidates_Per_District_And_Seven_Proposals_Per_Scope()
    {
        await using CivicDbContext dbContext = await CreateSeededContextAsync();

        await CivicDemoSeedData.SeedAsync(dbContext, NullLogger.Instance, TestContext.Current.CancellationToken);

        List<Candidate> candidates = await dbContext.Candidates.ToListAsync(TestContext.Current.CancellationToken);
        candidates.Count.ShouldBe(41 * 7);
        candidates
            .GroupBy(c => c.ElectoralDistrictId)
            .ShouldAllBe(g => g.Count() == 7);
        candidates.ShouldAllBe(c => !c.IsDeleted && c.IsActive && c.ElectionId == "2027-parliamentary");

        List<CivicUserProfile> profiles = await dbContext.UserProfiles
            .Where(p => p.Id >= CivicDemoSeedData.FirstSeedUserIntId)
            .ToListAsync(TestContext.Current.CancellationToken);
        profiles.Count.ShouldBe(41 * 7);
        profiles.ShouldAllBe(p => p.IsRegistrationComplete);
        profiles.Select(p => p.UserName).Distinct().Count().ShouldBe(41 * 7);

        List<Proposal> proposals = await dbContext.Proposals
            .IgnoreQueryFilters()
            .ToListAsync(TestContext.Current.CancellationToken);
        proposals.Count(p => p.IsPublished).ShouldBe(7 + (16 * 7) + 2 + 1);
        proposals.Count(p => !p.IsPublished).ShouldBe(2);
        proposals.Count(p => p.ScopeLevel == ProposalScopeLevel.Country && p.IsPublished).ShouldBe(7);
        proposals.Count(p => p.ScopeLevel == ProposalScopeLevel.Voivodeship && p.IsPublished).ShouldBe(16 * 7);
        proposals.Count(p => p.ScopeLevel == ProposalScopeLevel.District && p.ScopeId == 809).ShouldBe(2);
        proposals.Count(p => p.ScopeLevel == ProposalScopeLevel.Commune && p.ScopeId == 809064).ShouldBe(1);
    }

    [Fact]
    public async Task SeedAsync_Seeds_Minimal_Activity_For_Every_Seeded_Entity()
    {
        await using CivicDbContext dbContext = await CreateSeededContextAsync();

        await CivicDemoSeedData.SeedAsync(dbContext, NullLogger.Instance, TestContext.Current.CancellationToken);

        List<Guid> publishedProposalIds = await dbContext.Proposals
            .Where(p => p.IsPublished)
            .Select(p => p.Id)
            .ToListAsync(TestContext.Current.CancellationToken);
        List<Guid> proposalVoteProposalIds = await dbContext.ProposalVotes
            .Select(v => v.ProposalId)
            .ToListAsync(TestContext.Current.CancellationToken);
        publishedProposalIds.ShouldAllBe(id => proposalVoteProposalIds.Contains(id));

        List<Guid> candidateIds = await dbContext.Candidates.Select(c => c.Id).ToListAsync(TestContext.Current.CancellationToken);
        List<Guid> candidateVoteCandidateIds = await dbContext.CandidateVotes
            .Select(v => v.CandidateId)
            .ToListAsync(TestContext.Current.CancellationToken);
        candidateIds.ShouldAllBe(id => candidateVoteCandidateIds.Contains(id));

        (await dbContext.CandidateSentimentVotes.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(41 * 7);
        (await dbContext.CandidateSentimentVotes
            .CountAsync(v => v.Sentiment == CandidateSentiment.Like, TestContext.Current.CancellationToken)).ShouldBe(41 * 7);
        (await dbContext.CandidateTags.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(41 * 7);
        (await dbContext.ProposalTags.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(publishedProposalIds.Count);
        (await dbContext.Tags.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(8);
        (await dbContext.Referrals.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(41 * 6);
        (await dbContext.ReferralPointVotes.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(41);
        (await dbContext.ProposalApprovals.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(2);
    }

    [Fact]
    public async Task SeedAsync_Is_Idempotent_On_A_Second_Run()
    {
        await using CivicDbContext dbContext = await CreateSeededContextAsync();

        await CivicDemoSeedData.SeedAsync(dbContext, NullLogger.Instance, TestContext.Current.CancellationToken);
        await CivicDemoSeedData.SeedAsync(dbContext, NullLogger.Instance, TestContext.Current.CancellationToken);

        (await dbContext.Candidates.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(41 * 7);
        (await dbContext.UserProfiles
            .CountAsync(p => p.Id >= CivicDemoSeedData.FirstSeedUserIntId, TestContext.Current.CancellationToken)).ShouldBe(41 * 7);
        (await dbContext.Proposals.IgnoreQueryFilters()
            .CountAsync(TestContext.Current.CancellationToken)).ShouldBe(122 + 2);
        (await dbContext.CandidateVotes.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(41 * 7);
        (await dbContext.ProposalVotes.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(122);
        (await dbContext.Referrals.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(41 * 6);
    }

    private static async Task<CivicDbContext> CreateSeededContextAsync()
    {
        var tenantInfo = new AppTenantInfo("root", "Root", string.Empty, "admin@root.com", "test");
        var tenantContext = Substitute.For<IMultiTenantContext<AppTenantInfo>>();
        tenantContext.TenantInfo.Returns(tenantInfo);
        var accessor = Substitute.For<IMultiTenantContextAccessor<AppTenantInfo>>();
        accessor.MultiTenantContext.Returns(tenantContext);
        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns("Development");

        var options = new DbContextOptionsBuilder<CivicDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var dbContext = new CivicDbContext(
            accessor,
            options,
            Options.Create(new DatabaseOptions()),
            environment);

        await dbContext.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);

        IReadOnlyList<ElectoralDistrict> districts = CivicSeedData.BuildElectoralDistricts();
        dbContext.ElectoralDistricts.AddRange(districts);
        dbContext.Countries.Add(Country.Create(Country.PolandId, "Polska"));
        // The production starter proposals are already on a real database when
        // seed-demo runs; the demo seed must treat them as part of its seven.
        dbContext.Proposals.AddRange(CivicSeedData.BuildProposals());

        foreach (int code in VoivodeshipCodes)
        {
            dbContext.Voivodeships.Add(Voivodeship.Create(code, $"Województwo {code}"));
        }

        for (int i = 0; i < districts.Count; i++)
        {
            int districtCode = 1000 + i;
            var powiat = District.Create(districtCode, VoivodeshipCodes[i % VoivodeshipCodes.Length], $"Powiat {i + 1}");
            powiat.MapElectoralDistrict(districts[i].Id);
            dbContext.Districts.Add(powiat);
            dbContext.Communes.Add(Commune.Create((districtCode * 100) + 1, districtCode, $"Gmina {i + 1}", type: 3));
        }

        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        dbContext.ChangeTracker.Clear();
        return dbContext;
    }
}
