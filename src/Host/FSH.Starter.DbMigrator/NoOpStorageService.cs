using System.Diagnostics.CodeAnalysis;
using FSH.Framework.Shared.Storage;
using FSH.Framework.Storage;
using FSH.Framework.Storage.DTOs;
using FSH.Framework.Storage.Services;

namespace FSH.Starter.DbMigrator;

/// <summary>
/// Satisfies <see cref="IStorageService"/> in the migrator's DI graph without
/// touching real storage. The default Local provider requires
/// <c>IWebHostEnvironment</c>, which this generic-host process never
/// registers; the S3 provider would need bucket configuration the migrator
/// does not carry.
///
/// All operations throw — the migrator's code paths
/// (<c>ITenantService.MigrateTenantAsync</c> / <c>SeedTenantAsync</c>)
/// never use storage; they only construct storage-dependent services (via
/// the <c>IUserService</c> facade) while enumerating initializers. If a
/// future code path starts using storage during migration the throw makes
/// the misuse obvious.
/// </summary>
[SuppressMessage("Performance", "CA1812",
    Justification = "Activated by the DI container at runtime via AddSingleton<IStorageService, NoOpStorageService>; analyzer can't see that path.")]
internal sealed class NoOpStorageService : IStorageService
{
    private static InvalidOperationException Reject(string method) =>
        new($"IStorageService.{method} called from the DbMigrator — storage is not supported in the one-shot migrator. " +
            "If this code path is now needed at migration time, configure a storage provider in DbMigrator's host options.");

    public Task<string> UploadAsync<T>(
        FileUploadRequest request,
        FileType fileType,
        CancellationToken cancellationToken = default) where T : class => throw Reject(nameof(UploadAsync));

    public Task<FileDownloadResponse?> DownloadAsync(
        string path,
        CancellationToken cancellationToken = default) => throw Reject(nameof(DownloadAsync));

    public Task<bool> ExistsAsync(
        string path,
        CancellationToken cancellationToken = default) => throw Reject(nameof(ExistsAsync));

    public Task<long> GetSizeAsync(string path, CancellationToken cancellationToken = default) =>
        throw Reject(nameof(GetSizeAsync));

    public Task RemoveAsync(string path, CancellationToken cancellationToken = default) =>
        throw Reject(nameof(RemoveAsync));

    public Task CopyAsync(string sourceKey, string destinationKey, CancellationToken cancellationToken = default) =>
        throw Reject(nameof(CopyAsync));

    public Task<PresignedUploadUrl> GenerateUploadUrlAsync(
        string storageKey,
        string contentType,
        long maxBytes,
        TimeSpan ttl,
        CancellationToken cancellationToken = default) => throw Reject(nameof(GenerateUploadUrlAsync));

    public Task<Uri> GenerateDownloadUrlAsync(
        string storageKey,
        TimeSpan ttl,
        string? responseContentDisposition = null,
        CancellationToken cancellationToken = default) => throw Reject(nameof(GenerateDownloadUrlAsync));

    public Task<StoredObjectMetadata?> HeadObjectAsync(
        string storageKey,
        CancellationToken cancellationToken = default) => throw Reject(nameof(HeadObjectAsync));

#pragma warning disable CA1055 // Uri vs string — mirrors IStorageService declaration; see its remarks.
    public string BuildPublicUrl(string storageKey) => throw Reject(nameof(BuildPublicUrl));
#pragma warning restore CA1055
}
