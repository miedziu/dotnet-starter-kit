using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Shared.Multitenancy;
using FSH.Framework.Shared.Persistence;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Profiles;
using FSH.Modules.Identity.Contracts.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Civic.Tests.Features;

public sealed class CivicProfileIntIdResolverCacheTests : IDisposable
{
    private static readonly Guid UserGuid = Guid.Parse("7f1c2a4e-5b6d-4e8f-9a0b-1c2d3e4f5a6b");
    private static readonly Guid OtherUserGuid = Guid.Parse("8f1c2a4e-5b6d-4e8f-9a0b-1c2d3e4f5a6c");

    private readonly CivicDbContext _db;
    private readonly IUserIntIdResolver _identityIntIds;
    private readonly IMultiTenantContextAccessor<AppTenantInfo> _tenantAccessor;
    private CivicProfileIntIdResolver _sut = null!;

    public CivicProfileIntIdResolverCacheTests()
    {
        _tenantAccessor = Substitute.For<IMultiTenantContextAccessor<AppTenantInfo>>();
        _tenantAccessor.MultiTenantContext.Returns(
            new MultiTenantContext<AppTenantInfo>(new AppTenantInfo("root", "root")));

        _db = CreateContext(_tenantAccessor);
        _db.Database.EnsureCreated();
        _db.UserProfiles.Add(CivicUserProfile.StartRegistration(
            42, "token", DateTime.UtcNow.AddHours(1)));
        _db.SaveChanges();

        _identityIntIds = Substitute.For<IUserIntIdResolver>();
    }

    private static CivicDbContext CreateContext(
        IMultiTenantContextAccessor<AppTenantInfo> accessor)
    {
        var options = new DbContextOptionsBuilder<CivicDbContext>()
            .UseInMemoryDatabase($"civic-intid-cache-{Guid.NewGuid():N}")
            .Options;

        var settings = Options.Create(new DatabaseOptions
        {
            Provider = "postgresql",
            ConnectionString = string.Empty,
            MigrationsAssembly = "FSH.Starter.Migrations.PostgreSQL",
        });

        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns("Production");

        return new CivicDbContext(accessor, options, settings, environment);
    }

    private CivicProfileIntIdResolver CreateSut()
    {
        var services = new ServiceCollection();
        services.AddHybridCache();
        HybridCache cache = services.BuildServiceProvider().GetRequiredService<HybridCache>();

        _sut = new CivicProfileIntIdResolver(
            _db,
            _identityIntIds,
            cache);
        return _sut;
    }

    #region Happy Path

    [Fact]
    public async Task ResolveAsync_Should_CacheIdentityMapping_When_CalledTwice()
    {
        // Arrange
        _identityIntIds
            .GetIntIdAsync(UserGuid.ToString(), Arg.Any<CancellationToken>())
            .Returns(42);
        var sut = CreateSut();

        // Act
        int? first = await sut.ResolveAsync(UserGuid, CancellationToken.None);
        int? second = await sut.ResolveAsync(UserGuid, CancellationToken.None);

        // Assert
        first.ShouldBe(42);
        second.ShouldBe(42);
        await _identityIntIds.Received(1).GetIntIdAsync(
            UserGuid.ToString(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ResolveAsync_Should_CachePerUser_When_MultipleUsersResolved()
    {
        // Arrange
        _identityIntIds
            .GetIntIdAsync(UserGuid.ToString(), Arg.Any<CancellationToken>())
            .Returns(42);
        _identityIntIds
            .GetIntIdAsync(OtherUserGuid.ToString(), Arg.Any<CancellationToken>())
            .Returns(43);
        var sut = CreateSut();

        // Act
        int? firstUserFirst = await sut.ResolveAsync(UserGuid, CancellationToken.None);
        int? firstUserSecond = await sut.ResolveAsync(UserGuid, CancellationToken.None);
        int? otherUserFirst = await sut.ResolveAsync(OtherUserGuid, CancellationToken.None);
        int? otherUserSecond = await sut.ResolveAsync(OtherUserGuid, CancellationToken.None);

        // Assert — each Guid has its own cache entry (the other user has no
        // profile, so resolves to null from its own cached mapping).
        firstUserFirst.ShouldBe(42);
        firstUserSecond.ShouldBe(42);
        otherUserFirst.ShouldBeNull();
        otherUserSecond.ShouldBeNull();
        await _identityIntIds.Received(1).GetIntIdAsync(
            UserGuid.ToString(), Arg.Any<CancellationToken>());
        await _identityIntIds.Received(1).GetIntIdAsync(
            OtherUserGuid.ToString(), Arg.Any<CancellationToken>());
    }

    #endregion

    #region Edge Cases

    [Fact]
    public async Task ResolveAsync_Should_NotCacheMissingUser_When_IdentityNotFound()
    {
        // Arrange
        _identityIntIds
            .GetIntIdAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new NotFoundException("User not found."));
        var sut = CreateSut();

        // Act
        int? first = await sut.ResolveAsync(UserGuid, CancellationToken.None);
        int? second = await sut.ResolveAsync(UserGuid, CancellationToken.None);

        // Assert
        first.ShouldBeNull();
        second.ShouldBeNull();
        await _identityIntIds.Received(2).GetIntIdAsync(
            UserGuid.ToString(), Arg.Any<CancellationToken>());
    }

    #endregion

    public void Dispose() => _db.Dispose();
}
