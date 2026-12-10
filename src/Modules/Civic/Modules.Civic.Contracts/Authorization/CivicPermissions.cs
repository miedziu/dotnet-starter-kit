using FSH.Framework.Shared.Constants;

namespace FSH.Modules.Civic.Contracts.Authorization;

/// <summary>
/// Permissions owned by the Civic module.
///
/// Only the write side is permission-gated. Territories, electoral districts,
/// candidate profiles and published proposal listings are public read
/// endpoints - an anonymous visitor must be able to browse before signing in
/// to vote or post. Handler-level checks (Registered user, territory scope,
/// reputation) gate the finer rules inside individual writes.
/// </summary>
public static class CivicPermissions
{
    public static class ElectoralDistricts
    {
        public const string Resource = "Civic.ElectoralDistricts";
        public const string View = $"Permissions.{Resource}.View";
        public const string Update = $"Permissions.{Resource}.Update";
    }

    public static class Territories
    {
        public const string Resource = "Civic.Territories";
        public const string View = $"Permissions.{Resource}.View";
    }

    public static class Candidates
    {
        public const string Resource = "Civic.Candidates";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string VoteAction = "Vote";
        public const string Vote = $"Permissions.{Resource}.{VoteAction}";
    }

    public static class Proposals
    {
        public const string Resource = "Civic.Proposals";
        public const string VoteAction = "Vote";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Manage = $"Permissions.{Resource}.Manage";
        public const string Vote = $"Permissions.{Resource}.{VoteAction}";
    }

    public static class Users
    {
        public const string Resource = "Civic.Users";
        public const string View = $"Permissions.{Resource}.View";
        public const string ManageReputation = $"Permissions.{Resource}.ManageReputation";
    }

    public static class Chats
    {
        public const string Resource = "Civic.Chats";
        public const string View = $"Permissions.{Resource}.View";
        public const string PostAction = "Post";
        public const string Post = $"Permissions.{Resource}.{PostAction}";
        public const string Manage = $"Permissions.{Resource}.Manage";
    }

    public static class Points
    {
        public const string Resource = "Civic.Points";
        public const string View = $"Permissions.{Resource}.View";
        public const string VoteReferralValueAction = "VoteReferralValue";
        public const string VoteReferralValue = $"Permissions.{Resource}.{VoteReferralValueAction}";
    }

    public static IReadOnlyList<FshPermission> All { get; } =
    [
        new("View Electoral Districts", ActionConstants.View, ElectoralDistricts.Resource, IsBasic: true),
        new("Update Electoral Districts", ActionConstants.Update, ElectoralDistricts.Resource),

        new("View Territories", ActionConstants.View, Territories.Resource, IsBasic: true),

        new("View Candidates", ActionConstants.View, Candidates.Resource, IsBasic: true),
        new("Create Candidate Profiles", ActionConstants.Create, Candidates.Resource, IsBasic: true),
        new("Update Candidate Profiles", ActionConstants.Update, Candidates.Resource, IsBasic: true),
        // Voting on proposals/candidates and posting is the product's core
        // citizen action: every signed-in account gets it by default.
        new("Vote For Candidates", Candidates.VoteAction, Candidates.Resource, IsBasic: true),

        new("View Proposals", ActionConstants.View, Proposals.Resource, IsBasic: true),
        new("Create Proposals", ActionConstants.Create, Proposals.Resource, IsBasic: true),
        new("Update Proposals", ActionConstants.Update, Proposals.Resource, IsBasic: true),
        new("Manage Proposals", "Manage", Proposals.Resource),
        new("Vote On Proposals", Proposals.VoteAction, Proposals.Resource, IsBasic: true),

        new("View Users", ActionConstants.View, Users.Resource, IsBasic: true),
        new("Manage Reputation", "ManageReputation", Users.Resource),

        new("View Unit Chats", ActionConstants.View, Chats.Resource, IsBasic: true),
        new("Post In Unit Chats", Chats.PostAction, Chats.Resource, IsBasic: true),
        new("Manage Unit Chats", "Manage", Chats.Resource),

        new("View Points", ActionConstants.View, Points.Resource, IsBasic: true),
        new("Vote On Referral Value", Points.VoteReferralValueAction, Points.Resource, IsBasic: true),
    ];
}
