using FSH.Framework.Shared.Constants;

namespace FSH.Modules.Civic.Contracts.Authorization;

/// <summary>
/// Permissions owned by the Civic module.
///
/// Only the write side is permission-gated. Districts, representative profiles
/// and demand listings are public read endpoints - an anonymous visitor must be
/// able to search before signing in to vote.
/// </summary>
public static class CivicPermissions
{
    public static class Districts
    {
        public const string Resource = "Civic.Districts";
        public const string View = $"Permissions.{Resource}.View";
        public const string Update = $"Permissions.{Resource}.Update";
    }

    public static class Representatives
    {
        public const string Resource = "Civic.Representatives";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
    }

    public static class Demands
    {
        public const string Resource = "Civic.Demands";
        public const string VoteAction = "Vote";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Vote = $"Permissions.{Resource}.{VoteAction}";
    }

    public static IReadOnlyList<FshPermission> All { get; } =
    [
        new("View Districts", ActionConstants.View, Districts.Resource, IsBasic: true),
        new("Update Districts", ActionConstants.Update, Districts.Resource),

        new("View Representatives", ActionConstants.View, Representatives.Resource, IsBasic: true),
        new("Create Representatives", ActionConstants.Create, Representatives.Resource),
        new("Update Representatives", ActionConstants.Update, Representatives.Resource),

        new("View Demands", ActionConstants.View, Demands.Resource, IsBasic: true),
        new("Create Demands", ActionConstants.Create, Demands.Resource),
        // Voting is the product's core citizen action: every signed-in account
        // gets it by default, so it is a basic permission.
        new("Vote On Demands", Demands.VoteAction, Demands.Resource, IsBasic: true),
    ];
}
