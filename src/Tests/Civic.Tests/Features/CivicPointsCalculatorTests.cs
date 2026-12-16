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
using Microsoft.Extensions.Logging.Abstractions;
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
    public async Task GetReferralSnapshotAsync_Uses_Stored_Average_Above_Threshold()
    {
        AddVotes(11, 20);
        SetStoredAverage("16");

        (int voteCount, int value) = await CivicPointsCalculator
            .GetReferralSnapshotAsync(_db, CancellationToken.None);

        voteCount.ShouldBe(11);
        value.ShouldBe(16);
    }

    [Fact]
    public async Task GetReferralPointValueAsync_Returns_Stored_Value_Ignoring_Live_Count()
    {
        // The threshold gate is applied by the daily recalculation when it
        // writes the stored value; readers take it as-is.
        AddVotes(5, 20);
        SetStoredAverage("20");

        int value = await CivicPointsCalculator
            .GetReferralPointValueAsync(_db, CancellationToken.None);

        value.ShouldBe(20);
    }

    [Fact]
    public async Task RecalculateStoredAverageAsync_Stores_Minimum_Below_Threshold()
    {
        AddVotes(5, 20);

        int stored = await CivicPointsCalculator
            .RecalculateStoredAverageAsync(_db, logger: null, CancellationToken.None);

        stored.ShouldBe(ReferralPointVote.MinimumValue);
        (await _db.CivicSettings.SingleAsync()).Value.ShouldBe("10");
    }

    [Fact]
    public async Task GetReferralPointValueAsync_Uses_Stored_Average_Above_Threshold()
    {
        AddVotes(11, 10);
        SetStoredAverage("16");

        int value = await CivicPointsCalculator
            .GetReferralPointValueAsync(_db, CancellationToken.None);

        value.ShouldBe(16);
    }

    [Fact]
    public async Task GetReferralSnapshotAsync_Uses_Default_When_Setting_Missing_Without_Creating_It()
    {
        AddVotes(11, 20);

        (int voteCount, int value) = await CivicPointsCalculator
            .GetReferralSnapshotAsync(_db, CancellationToken.None);

        voteCount.ShouldBe(11);
        value.ShouldBe(ReferralPointVote.MinimumValue);
        (await _db.CivicSettings.CountAsync()).ShouldBe(0);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("15.5")]
    public async Task GetReferralSnapshotAsync_Uses_Default_When_Stored_Value_Unparsable(string? raw)
    {
        AddVotes(11, 20);
        SetStoredAverage(raw);

        (int voteCount, int value) = await CivicPointsCalculator
            .GetReferralSnapshotAsync(_db, CancellationToken.None);

        voteCount.ShouldBe(11);
        value.ShouldBe(ReferralPointVote.MinimumValue);
    }

    [Theory]
    [InlineData("99", 20)]
    [InlineData("3", 10)]
    [InlineData("-5", 10)]
    public async Task GetReferralSnapshotAsync_Clamps_Out_Of_Range_Stored_Value(string raw, int expected)
    {
        AddVotes(11, 20);
        SetStoredAverage(raw);

        (int voteCount, int value) = await CivicPointsCalculator
            .GetReferralSnapshotAsync(_db, CancellationToken.None);

        voteCount.ShouldBe(11);
        value.ShouldBe(expected);
    }

    [Fact]
    public async Task RecalculateStoredAverageAsync_Stores_Rounded_Average_As_Int_String()
    {
        // 6 x 16 + 5 x 15 = 171 / 11 = 15.545... -> rounds to 16.
        AddVotesValues([16, 16, 16, 16, 16, 16, 15, 15, 15, 15, 15]);

        int average = await CivicPointsCalculator
            .RecalculateStoredAverageAsync(_db, logger: null, CancellationToken.None);

        average.ShouldBe(16);
        CivicSetting stored = await _db.CivicSettings.SingleAsync();
        stored.Key.ShouldBe(CivicSetting.ReferralAverageValueKey);
        stored.Value.ShouldBe("16");
    }

    [Fact]
    public async Task RecalculateStoredAverageAsync_Stores_Minimum_When_No_Votes()
    {
        int average = await CivicPointsCalculator
            .RecalculateStoredAverageAsync(_db, logger: null, CancellationToken.None);

        average.ShouldBe(ReferralPointVote.MinimumValue);
        (await _db.CivicSettings.SingleAsync()).Value.ShouldBe("10");
    }

    [Fact]
    public async Task RecalculateStoredAverageAsync_Updates_Existing_Setting_Row()
    {
        SetStoredAverage("11");
        AddVotes(11, 18);

        int average = await CivicPointsCalculator
            .RecalculateStoredAverageAsync(_db, logger: null, CancellationToken.None);

        average.ShouldBe(18);
        (await _db.CivicSettings.CountAsync()).ShouldBe(1);
        (await _db.CivicSettings.SingleAsync()).Value.ShouldBe("18");
    }

    [Fact]
    public async Task SeedAsync_Creates_Default_Referral_Average_Once()
    {
        await CivicSeedData.SeedAsync(_db, NullLogger.Instance, CancellationToken.None);
        await CivicSeedData.SeedAsync(_db, NullLogger.Instance, CancellationToken.None);

        CivicSetting stored = await _db.CivicSettings.SingleAsync();
        stored.Key.ShouldBe(CivicSetting.ReferralAverageValueKey);
        stored.Value.ShouldBe("10");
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

    private void AddVotesValues(IReadOnlyList<int> values)
    {
        for (int i = 0; i < values.Count; i++)
        {
            _db.ReferralPointVotes.Add(ReferralPointVote.Cast(i + 1, values[i]));
        }

        _db.SaveChanges();
    }

    private void SetStoredAverage(string? value)
    {
        _db.CivicSettings.Add(CivicSetting.Create(CivicSetting.ReferralAverageValueKey, value));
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
