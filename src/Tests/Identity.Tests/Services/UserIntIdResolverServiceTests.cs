using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Shared.Multitenancy;
using FSH.Framework.Shared.Persistence;
using FSH.Modules.Identity.Data;
using FSH.Modules.Identity.Domain;
using FSH.Modules.Identity.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Identity.Tests.Services;

public sealed class UserIntIdResolverServiceTests : IDisposable
{
    private static readonly Guid UserGuid = Guid.Parse("7f1c2a4e-5b6d-4e8f-9a0b-1c2d3e4f5a6b");

    private readonly IdentityDbContext _db;
    private readonly UserIntIdResolverService _sut;

    public UserIntIdResolverServiceTests()
    {
        _db = CreateContext();
        _db.Database.EnsureCreated();
        _db.Users.Add(new FshUser
        {
            Id = UserGuid.ToString(),
            IntId = 42,
            UserName = "jan.nowak",
            Email = "jan@example.com",
        });
        _db.SaveChanges();

        _sut = new UserIntIdResolverService(_db);
    }

    private static IdentityDbContext CreateContext()
    {
        var accessor = Substitute.For<IMultiTenantContextAccessor<AppTenantInfo>>();
        accessor.MultiTenantContext.Returns(new MultiTenantContext<AppTenantInfo>(
            new AppTenantInfo(MultitenancyConstants.Root.Id, MultitenancyConstants.Root.Id)));

        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseInMemoryDatabase($"identity-intid-{Guid.NewGuid():N}")
            .Options;

        var settings = Options.Create(new DatabaseOptions
        {
            Provider = "postgresql",
            ConnectionString = string.Empty,
            MigrationsAssembly = "FSH.Starter.Migrations.PostgreSQL",
        });

        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns("Production");

        return new IdentityDbContext(accessor, options, settings, environment);
    }

    #region Happy Path

    [Fact]
    public async Task GetIntIdAsync_Should_ReturnIntId_When_UserExists()
    {
        // Arrange
        string userId = UserGuid.ToString();

        // Act
        int intId = await _sut.GetIntIdAsync(userId, CancellationToken.None);

        // Assert
        intId.ShouldBe(42);
    }

    [Fact]
    public async Task GetGuidAsync_Should_ReturnGuid_When_UserExists()
    {
        // Act
        Guid guid = await _sut.GetGuidAsync(42, CancellationToken.None);

        // Assert
        guid.ShouldBe(UserGuid);
    }

    #endregion

    #region Edge Cases

    [Fact]
    public async Task GetIntIdAsync_Should_ThrowNotFound_When_UserMissing()
    {
        // Act & Assert
        await Should.ThrowAsync<NotFoundException>(
            () => _sut.GetIntIdAsync(Guid.NewGuid().ToString(), CancellationToken.None));
    }

    [Fact]
    public async Task GetGuidAsync_Should_ThrowNotFound_When_IntIdMissing()
    {
        // Act & Assert
        await Should.ThrowAsync<NotFoundException>(
            () => _sut.GetGuidAsync(999, CancellationToken.None));
    }

    [Fact]
    public async Task GetIntIdAsync_Should_ThrowArgument_When_UserIdBlank()
    {
        // Act & Assert
        await Should.ThrowAsync<ArgumentException>(
            () => _sut.GetIntIdAsync(" ", CancellationToken.None));
    }

    #endregion

    public void Dispose() => _db.Dispose();
}
