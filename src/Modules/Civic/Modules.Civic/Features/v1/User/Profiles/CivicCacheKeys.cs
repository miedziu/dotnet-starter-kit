namespace FSH.Modules.Civic.Features.v1.Profiles;

/// <summary>
/// Module-local cache keys. The shared <c>CacheKeys</c> catalog lives in
/// vendored BuildingBlocks and stays untouched by Civic.
/// </summary>
internal static class CivicCacheKeys
{
    /// <summary>
    /// Key for the Guid→IntId mapping of one user. No tenant segment: Civic
    /// is global and this product is single-tenant (root), so the mapping is
    /// the same for every request. Revisit if multi-tenancy is ever enabled.
    /// </summary>
    public static string UserIntId(Guid userId) => $"civic:uid:{userId}";
}
