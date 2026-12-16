using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Shared.Multitenancy;
using FSH.Framework.Shared.Persistence;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1;
using FSH.Modules.Civic.Features.v1.Points;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Civic.Tests.Features;

public sealed class CivicPointsCalculatorTests : IDisposable
{
    private readonly CivicDbContext _db = CreateContext();

    [Fact]
    public async Task GetReferralSnapshotAsync_Returns_Minimum_When_No_Votes()
    {
        (int voteCount, int value) = await CivicPointsCalculator
            .GetReferralSnapshotAsync(_db, CancellationToken.None);

        voteCount.ShouldBe(0);
        value.ShouldBe(ReferralPointVote.MinimumValue);
    }

    [Fact]
    public async Task GetReferralSnapshotAsync_Returns_Minimum_At_Threshold()
    {
        AddVotes(10, 20);

        (int voteCount, int value) = await CivicPointsCalculator
            .GetReferralSnapshotAsync(_db, CancellationToken.None);

        voteCount.ShouldBe(10);
        value.ShouldBe(ReferralPointVote.MinimumValue);
    }

    [Fact]
    public async Task GetReferralSnapshotAsync_Uses_Rounded_Average_Above_Threshold()
    {
        AddVotes(11, 16);

        (int voteCount, int value) = await CivicPointsCalculator
            .GetReferralSnapshotAsync(_db, CancellationToken.None);

        voteCount.ShouldBe(11);
        value.ShouldBe(16);
    }

    [Theory]
    [InlineData("plain", "%plain%")]
    [InlineData("100%", "%100\\%%")]
    [InlineData("a_b", "%a\\_b%")]
    [InlineData("a\\b", "%a\\\\b%")]
    [InlineData("%_", "%\\%\\_%")]
    public void ContainsPattern_Escapes_Like_Wildcards(string term, string expected)
    {
        LikePattern.ContainsPattern(term).ShouldBe(expected);
    }

    private void AddVotes(int count, int value)
    {
        for (int userIntId = 1; userIntId <= count; userIntId++)
        {
            _db.ReferralPointVotes.Add(ReferralPointVote.Cast(userIntId, value));
        }

        _db.SaveChanges();
    }

    private static CivicDbContext CreateContext()
    {
        var tenantAccessor = Substitute.For<IMultiTenantContextAccessor<AppTenantInfo>>();
        tenantAccessor.MultiTenantContext.Returns(
            new MultiTenantContext<AppTenantInfo>(new AppTenantInfo("root", "root")));

        var options = new DbContextOptionsBuilder<CivicDbContext>()
            .UseInMemoryDatabase($"civic-points-{Guid.NewGuid():N}")
            .Options;

        var settings = Options.Create(new DatabaseOptions
        {
            Provider = "postgresql",
            ConnectionString = string.Empty,
            MigrationsAssembly = "FSH.Starter.Migrations.PostgreSQL",
        });

        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns("Production");

        var db = new CivicDbContext(tenantAccessor, options, settings, environment);
        db.Database.EnsureCreated();
        return db;
    }

    public void Dispose() => _db.Dispose();
}
