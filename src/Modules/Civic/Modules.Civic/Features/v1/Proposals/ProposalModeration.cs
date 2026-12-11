using FSH.Framework.Core.Context;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Profiles;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Proposals;

/// <summary>Shared viewer/author helpers for proposal reputation events.</summary>
internal static class ProposalModeration
{
    public static async Task<CivicUserProfile?> LoadViewerAsync(
        CivicDbContext dbContext,
        ICivicProfileIntIdResolver profileResolver,
        ICurrentUser currentUser,
        bool tracked,
        CancellationToken cancellationToken)
    {
        Guid userId = currentUser.GetUserId();
        if (userId == Guid.Empty)
        {
            return null;
        }

        return tracked
            ? await profileResolver.LoadTrackedProfileAsync(userId, cancellationToken)
                .ConfigureAwait(false)
            : await profileResolver.LoadProfileAsync(userId, cancellationToken)
                .ConfigureAwait(false);
    }

    public static bool IsModerator(CivicUserProfile? profile) =>
        profile is not null && profile.Reputation >= CivicUserProfile.ModeratorReputationThreshold;

    /// <summary>Grants the +1 accepted-proposal bonus to a human author exactly once.</summary>
    public static async Task ApplyAcceptanceBonusAsync(
        CivicDbContext dbContext,
        Proposal proposal,
        CancellationToken cancellationToken)
    {
        if (proposal.AuthorUserIntId is null || !proposal.TryMarkAcceptanceBonusApplied())
        {
            return;
        }

        CivicUserProfile? author = await dbContext.UserProfiles
            .FirstOrDefaultAsync(p => p.Id == proposal.AuthorUserIntId.Value, cancellationToken)
            .ConfigureAwait(false);
        author?.AdjustReputation(+1);
    }
}
