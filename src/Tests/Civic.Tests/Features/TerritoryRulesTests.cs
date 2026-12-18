using System.Globalization;
using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Shared.Multitenancy;
using FSH.Framework.Shared.Persistence;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Profiles;
using FSH.Modules.Civic.Contracts.v1.Territories;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Chats;
using FSH.Modules.Civic.Features.v1.Profiles;
using FSH.Modules.Civic.Features.v1.Profiles.ChangeTerritory;
using FSH.Modules.Civic.Features.v1.Proposals;
using FSH.Modules.Civic.Features.v1.Territories;
using FSH.Modules.Civic.Features.v1.Territories.GetCitiesByCommune;
using FSH.Modules.Civic.Features.v1.Territories.GetCityByCode;
using FSH.Modules.Civic.Features.v1.Territories.GetCommuneByCode;
using FSH.Modules.Civic.Features.v1.Territories.GetCommunesByDistrict;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Civic.Tests.Features;

public sealed class TerritoryRulesTests
{
    private const int VoivodeshipCode = 8;
    private const int DistrictCode = 809;
    private const int SingleCityCommuneCode = 809064;
    private const int MultiCityCommuneCode = 809065;
    private const int SingleCityCode = 8090641;
    private const int MultiCityCodeA = 8090651;
    private const int MultiCityCodeB = 8090652;

    [Fact]
    public void ProposalScope_Parses_City_And_Matches_Profile_City()
    {
        ProposalScope.ParseLevel("CITY").ShouldBe(ProposalScopeLevel.City);
        ProposalScope.ParseLevel("City").ShouldBe(ProposalScopeLevel.City);
        ProposalScope.ParseLevel("commune").ShouldBe(ProposalScopeLevel.Commune);

        ProposalScope.Includes(ProposalScopeLevel.City, MultiCityCodeB, 8, 809, 809065, MultiCityCodeB)
            .ShouldBeTrue();
        ProposalScope.Includes(ProposalScopeLevel.City, MultiCityCodeB, 8, 809, 809065, MultiCityCodeA)
            .ShouldBeFalse();
        ProposalScope.Includes(ProposalScopeLevel.City, MultiCityCodeB, 8, 809, 809065, null)
            .ShouldBeFalse();
    }

    [Fact]
    public void CommuneLabels_Add_Type_Only_When_Disambiguating()
    {
        CommuneLabels.Format("Sulechów", 4, disambiguate: false).ShouldBe("Sulechów");
        CommuneLabels.Format("Sulechów", 4, disambiguate: true).ShouldBe("Sulechów (miasto)");
        CommuneLabels.Format("Sulechów", 5, disambiguate: true).ShouldBe("Sulechów (obszar wiejski)");
        CommuneLabels.Format("X", 1, disambiguate: true).ShouldBe("X (gmina miejska)");
        CommuneLabels.Format("X", 8, disambiguate: true).ShouldBe("X (dzielnica)");
        CommuneLabels.Format("X", 9, disambiguate: true).ShouldBe("X (delegatura)");
    }

    [Fact]
    public async Task ValidateAsync_Allows_District_Only_Selection()
    {
        await using CivicDbContext dbContext = await CreateContextAsync();

        TerritorySelection selection = await TerritoryValidator.ValidateAsync(
            dbContext,
            VoivodeshipCode,
            DistrictCode,
            communeCode: null,
            cityCode: null,
            TestContext.Current.CancellationToken);

        selection.District.Id.ShouldBe(DistrictCode);
        selection.CommuneCode.ShouldBeNull();
        selection.CityCode.ShouldBeNull();
    }

    [Fact]
    public async Task ValidateAsync_AutoFills_The_Only_City_Of_A_SingleCity_Commune()
    {
        await using CivicDbContext dbContext = await CreateContextAsync();

        TerritorySelection selection = await TerritoryValidator.ValidateAsync(
            dbContext,
            VoivodeshipCode,
            DistrictCode,
            SingleCityCommuneCode,
            cityCode: null,
            TestContext.Current.CancellationToken);

        selection.CommuneCode.ShouldBe(SingleCityCommuneCode);
        selection.CityCode.ShouldBe(SingleCityCode);
    }

    [Fact]
    public async Task ValidateAsync_Accepts_Optional_City_Of_MultiCity_Commune_And_Rejects_Foreign_City()
    {
        await using CivicDbContext dbContext = await CreateContextAsync();

        TerritorySelection withoutCity = await TerritoryValidator.ValidateAsync(
            dbContext,
            VoivodeshipCode,
            DistrictCode,
            MultiCityCommuneCode,
            cityCode: null,
            TestContext.Current.CancellationToken);
        withoutCity.CommuneCode.ShouldBe(MultiCityCommuneCode);
        withoutCity.CityCode.ShouldBeNull();

        TerritorySelection withCity = await TerritoryValidator.ValidateAsync(
            dbContext,
            VoivodeshipCode,
            DistrictCode,
            MultiCityCommuneCode,
            MultiCityCodeB,
            TestContext.Current.CancellationToken);
        withCity.CityCode.ShouldBe(MultiCityCodeB);

        await Should.ThrowAsync<CustomException>(() => TerritoryValidator.ValidateAsync(
            dbContext,
            VoivodeshipCode,
            DistrictCode,
            MultiCityCommuneCode,
            SingleCityCode,
            TestContext.Current.CancellationToken));

        await Should.ThrowAsync<CustomException>(() => TerritoryValidator.ValidateAsync(
            dbContext,
            VoivodeshipCode,
            DistrictCode,
            communeCode: null,
            cityCode: MultiCityCodeA,
            TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ScopeExistsAsync_City_Scope_Requires_MultiCity_Commune()
    {
        await using CivicDbContext dbContext = await CreateContextAsync();

        (await TerritoryValidator.ScopeExistsAsync(
            dbContext, ProposalScopeLevel.City, MultiCityCodeA, TestContext.Current.CancellationToken))
            .ShouldBeTrue();
        (await TerritoryValidator.ScopeExistsAsync(
            dbContext, ProposalScopeLevel.City, SingleCityCode, TestContext.Current.CancellationToken))
            .ShouldBeFalse();
        (await TerritoryValidator.ScopeExistsAsync(
            dbContext, ProposalScopeLevel.City, 9999999, TestContext.Current.CancellationToken))
            .ShouldBeFalse();
        (await TerritoryValidator.ScopeExistsAsync(
            dbContext, ProposalScopeLevel.Commune, SingleCityCommuneCode, TestContext.Current.CancellationToken))
            .ShouldBeTrue();
    }

    [Fact]
    public async Task GetCommunesByDistrict_Filters_Empty_Communes_And_Disambiguates_Duplicate_Names()
    {
        await using CivicDbContext dbContext = await CreateContextAsync();

        IReadOnlyList<FSH.Modules.Civic.Contracts.Dtos.CommuneDto> communes =
            await new GetCommunesByDistrictQueryHandler(dbContext).Handle(
                new GetCommunesByDistrictQuery(DistrictCode),
                TestContext.Current.CancellationToken);

        communes.Select(c => c.Name).ShouldBe(
        [
            "Bolesławiec",
            "Sulechów (miasto)",
            "Sulechów (obszar wiejski)",
        ]);
        communes.Single(c => c.Code == SingleCityCommuneCode).CityCount.ShouldBe(1);
        communes.Single(c => c.Code == MultiCityCommuneCode).CityCount.ShouldBe(2);
        communes.ShouldNotContain(c => c.Code == 809066);
    }

    [Fact]
    public async Task GetCommuneByCode_Uses_The_Same_Disambiguation()
    {
        await using CivicDbContext dbContext = await CreateContextAsync();

        var handler = new GetCommuneByCodeQueryHandler(dbContext);
        var duplicate = await handler.Handle(
            new GetCommuneByCodeQuery(MultiCityCommuneCode),
            TestContext.Current.CancellationToken);
        var unique = await handler.Handle(
            new GetCommuneByCodeQuery(809061),
            TestContext.Current.CancellationToken);

        duplicate.Name.ShouldBe("Sulechów (obszar wiejski)");
        duplicate.CityCount.ShouldBe(2);
        unique.Name.ShouldBe("Bolesławiec");
    }

    [Fact]
    public async Task GetCitiesByCommune_Returns_Only_That_Communes_Cities_Ordered_By_Name()
    {
        await using CivicDbContext dbContext = await CreateContextAsync();

        IReadOnlyList<CityDto> cities = await new GetCitiesByCommuneQueryHandler(dbContext).Handle(
            new GetCitiesByCommuneQuery(MultiCityCommuneCode),
            TestContext.Current.CancellationToken);

        cities.Select(c => c.Name).ShouldBe(["Kruszyna", "Mozów"]);

        CityDto single = await new GetCityByCodeQueryHandler(dbContext).Handle(
            new GetCityByCodeQuery(SingleCityCode),
            TestContext.Current.CancellationToken);
        single.CommuneCode.ShouldBe(SingleCityCommuneCode);
        single.Kind.ShouldBe(96);

        await Should.ThrowAsync<CustomException>(() => new GetCityByCodeQueryHandler(dbContext)
            .Handle(new GetCityByCodeQuery(9999999), TestContext.Current.CancellationToken)
            .AsTask());
    }

    [Fact]
    public async Task ChatResolver_Allows_City_Posting_Only_For_Residents_Of_MultiCity_Communes()
    {
        await using CivicDbContext dbContext = await CreateContextAsync();
        Guid multiCityUser = Guid.NewGuid();
        Guid singleCityUser = Guid.NewGuid();

        CivicUserProfile multiProfile = CompletedProfile(42, MultiCityCommuneCode, MultiCityCodeA);
        CivicUserProfile singleProfile = CompletedProfile(43, SingleCityCommuneCode, SingleCityCode);

        var profileResolver = Substitute.For<ICivicProfileIntIdResolver>();
        profileResolver.LoadProfileAsync(multiCityUser, Arg.Any<CancellationToken>())
            .Returns(multiProfile);
        profileResolver.LoadProfileAsync(singleCityUser, Arg.Any<CancellationToken>())
            .Returns(singleProfile);

        var currentUser = Substitute.For<ICurrentUser>();
        currentUser.GetUserId().Returns(multiCityUser);
        var resolver = new CivicChatRoomResolver(dbContext, currentUser, profileResolver);

        ChatRoomContext? own = await resolver.ResolveAsync(
            "city", MultiCityCodeA.ToString(CultureInfo.InvariantCulture), TestContext.Current.CancellationToken);
        ChatRoomContext? other = await resolver.ResolveAsync(
            "city", MultiCityCodeB.ToString(CultureInfo.InvariantCulture), TestContext.Current.CancellationToken);

        own.ShouldNotBeNull();
        own.Name.ShouldBe("Kruszyna");
        own.CanPost.ShouldBeTrue();
        other.ShouldNotBeNull();
        other.Name.ShouldBe("Mozów");
        other.CanPost.ShouldBeFalse();

        currentUser.GetUserId().Returns(singleCityUser);
        ChatRoomContext? single = await resolver.ResolveAsync(
            "city", SingleCityCode.ToString(CultureInfo.InvariantCulture), TestContext.Current.CancellationToken);
        single.ShouldNotBeNull();
        single.Name.ShouldBe("Sulechów");
        single.CanPost.ShouldBeFalse();
    }

    [Fact]
    public async Task ChangeTerritory_Changing_City_Within_Commune_Does_Not_Count_As_Address_Change()
    {
        await using CivicDbContext dbContext = await CreateContextAsync();
        Guid userId = Guid.NewGuid();

        CivicUserProfile profile = CompletedProfile(42, MultiCityCommuneCode, MultiCityCodeA);
        dbContext.UserProfiles.Add(profile);
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        dbContext.ChangeTracker.Clear();

        var currentUser = Substitute.For<ICurrentUser>();
        currentUser.GetUserId().Returns(userId);
        var profileResolver = Substitute.For<ICivicProfileIntIdResolver>();
        profileResolver.LoadTrackedProfileAsync(userId, Arg.Any<CancellationToken>())
            .Returns(ci => dbContext.UserProfiles.FirstOrDefaultAsync(p => p.Id == 42, ci.Arg<CancellationToken>()));

        var handler = new ChangeTerritoryCommandHandler(dbContext, currentUser, profileResolver);
        CivicProfileDto result = await handler.Handle(
            new ChangeTerritoryCommand(VoivodeshipCode, DistrictCode, MultiCityCommuneCode, MultiCityCodeB),
            TestContext.Current.CancellationToken);

        result.CityCode.ShouldBe(MultiCityCodeB);
        CivicUserProfile reloaded = await dbContext.UserProfiles.SingleAsync(
            p => p.Id == 42,
            TestContext.Current.CancellationToken);
        reloaded.CityCode.ShouldBe(MultiCityCodeB);
        reloaded.AddressChangeCount.ShouldBe((byte)0);
        reloaded.LastAddressChangeDateUtc.ShouldBeNull();
    }

    private static CivicUserProfile CompletedProfile(int id, int communeCode, int cityCode)
    {
        CivicUserProfile profile = CivicUserProfile.StartRegistration(
            id,
            "token",
            DateTime.UtcNow.AddHours(1));
        profile.CompleteRegistration($"user{id}", "Jan", $"Nowak{id}");
        profile.SetTerritory(VoivodeshipCode, DistrictCode, communeCode, cityCode, null);
        return profile;
    }

    private static async Task<CivicDbContext> CreateContextAsync()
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

        dbContext.Countries.Add(Country.Create(Country.PolandId, "Polska"));
        dbContext.Voivodeships.Add(Voivodeship.Create(VoivodeshipCode, "Lubuskie"));
        dbContext.Districts.Add(District.Create(DistrictCode, VoivodeshipCode, "powiat zielonogórski"));

        // Unique commune name, single-city.
        dbContext.Communes.Add(Commune.Create(809061, DistrictCode, "Bolesławiec", type: 1));
        // Two same-name communes in the same powiat, both remaining.
        dbContext.Communes.Add(Commune.Create(SingleCityCommuneCode, DistrictCode, "Sulechów", type: 4));
        dbContext.Communes.Add(Commune.Create(MultiCityCommuneCode, DistrictCode, "Sulechów", type: 5));
        // No city rows: excluded from the picker.
        dbContext.Communes.Add(Commune.Create(809066, DistrictCode, "Pustkowo", type: 3));

        dbContext.Cities.Add(City.Create(8090611, 809061, "Bolesławiec", kind: 96));
        dbContext.Cities.Add(City.Create(SingleCityCode, SingleCityCommuneCode, "Sulechów", kind: 96));
        dbContext.Cities.Add(City.Create(MultiCityCodeA, MultiCityCommuneCode, "Kruszyna", kind: 1));
        dbContext.Cities.Add(City.Create(MultiCityCodeB, MultiCityCommuneCode, "Mozów", kind: 1));

        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        dbContext.ChangeTracker.Clear();
        return dbContext;
    }
}
