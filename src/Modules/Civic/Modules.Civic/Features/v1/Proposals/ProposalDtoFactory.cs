using System.Globalization;
using FSH.Framework.Shared.Constants;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Proposals;

/// <summary>Maps Proposal entities to DTOs with scope names, counts and the caller's rights resolved.</summary>
internal static class ProposalDtoFactory
{
    public const int PublicationThreshold = 2;

    public static bool IsAdmin(
        FSH.Framework.Core.Context.ICurrentUser currentUser) =>
        currentUser.IsAuthenticated() && currentUser.IsInRole(RoleConstants.Admin);

    public static async Task<ProposalDto> ToDtoAsync(
        CivicDbContext dbContext,
        Proposal proposal,
        CivicUserProfile? viewerProfile,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<ProposalDto> items = await ToDtoListAsync(
                dbContext,
                [proposal],
                viewerProfile,
                isAdmin,
                cancellationToken)
            .ConfigureAwait(false);
        return items[0];
    }

    public static async Task<IReadOnlyList<ProposalDto>> ToDtoListAsync(
        CivicDbContext dbContext,
        IReadOnlyList<Proposal> proposals,
        CivicUserProfile? viewerProfile,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(proposals);

        if (proposals.Count == 0)
        {
            return [];
        }

        DateTime now = DateTime.UtcNow;
        List<Guid> proposalIds = [.. proposals.Select(p => p.Id)];

        Dictionary<Guid, int> voteCounts = await dbContext.ProposalVotes
            .AsNoTracking()
            .Where(v => proposalIds.Contains(v.ProposalId))
            .GroupBy(v => v.ProposalId)
            .Select(g => new { ProposalId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ProposalId, x => x.Count, cancellationToken)
            .ConfigureAwait(false);

        HashSet<Guid> votedByViewer = viewerProfile is null
            ? []
            : [.. await dbContext.ProposalVotes
                .AsNoTracking()
                .Where(v => v.UserIntId == viewerProfile.Id && proposalIds.Contains(v.ProposalId))
                .Select(v => v.ProposalId)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false)];

        Dictionary<Guid, bool> myVotePublicByProposal = viewerProfile is null
            ? []
            : await dbContext.ProposalVotes
                .AsNoTracking()
                .Where(v => v.UserIntId == viewerProfile.Id && proposalIds.Contains(v.ProposalId))
                .Select(v => new { v.ProposalId, v.IsPublic })
                .ToDictionaryAsync(x => x.ProposalId, x => x.IsPublic, cancellationToken)
                .ConfigureAwait(false);

        Dictionary<Guid, List<string>> tagsByProposal = await TagSync
            .ProposalTagsByProposalAsync(dbContext, proposalIds, cancellationToken)
            .ConfigureAwait(false);

        List<ProposalApproval> approvals = await dbContext.ProposalApprovals
            .AsNoTracking()
            .Where(a => proposalIds.Contains(a.ProposalId))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        Dictionary<(ProposalScopeLevel, int), string> scopeNames = await ResolveScopeNamesAsync(
                dbContext,
                proposals,
                cancellationToken)
            .ConfigureAwait(false);

        bool isModerator = viewerProfile is not null && viewerProfile.Reputation >= CivicUserProfile.ModeratorReputationThreshold;

        return [.. proposals.Select(proposal =>
        {
            List<ProposalApproval> own = [.. approvals.Where(a => a.ProposalId == proposal.Id)];
            int approveWeight = own.Where(a => a.IsApprove).Sum(a => a.Weight);
            int approveCount = own.Count(a => a.IsApprove && a.Weight > 0);
            int disapproveCount = own.Count(a => !a.IsApprove && a.Weight > 0);
            bool isAuthor = viewerProfile is not null && proposal.AuthorUserIntId == viewerProfile.Id;
            bool inScope = ProposalScope.Includes(proposal, viewerProfile);

            bool canEdit = isAdmin
                || isModerator
                || (!proposal.IsPublished && viewerProfile is not null && viewerProfile.Reputation > 0 && inScope);

            bool canChangeEndDate = proposal.ProposalType == ProposalType.Dated
                && (isAdmin || isModerator || isAuthor);

            return new ProposalDto(
                proposal.Id,
                proposal.Title,
                proposal.Description,
                ProposalScope.LevelName(proposal.ScopeLevel),
                proposal.ScopeId,
                scopeNames.GetValueOrDefault((proposal.ScopeLevel, proposal.ScopeId), proposal.ScopeId.ToString(CultureInfo.InvariantCulture)),
                proposal.ProposalType.ToString(),
                proposal.EndDateUtc,
                proposal.IsPublished,
                proposal.IsOpenAt(now),
                voteCounts.GetValueOrDefault(proposal.Id),
                votedByViewer.Contains(proposal.Id),
                isAuthor,
                canEdit,
                canChangeEndDate,
                isAdmin || isModerator,
                isAdmin,
                isAdmin,
                proposal.CreatorReputationWeight + approveWeight,
                PublicationThreshold,
                approveCount,
                disapproveCount,
                proposal.CreatedAtUtc,
                proposal.BodyMarkdown,
                tagsByProposal.GetValueOrDefault(proposal.Id) ?? [],
                myVotePublicByProposal.GetValueOrDefault(proposal.Id));
        })];
    }

    private static async Task<Dictionary<(ProposalScopeLevel, int), string>> ResolveScopeNamesAsync(
        CivicDbContext dbContext,
        IReadOnlyList<Proposal> proposals,
        CancellationToken cancellationToken)
    {
        var names = new Dictionary<(ProposalScopeLevel, int), string>();

        foreach (ProposalScopeLevel level in proposals.Select(p => p.ScopeLevel).Distinct())
        {
            List<int> ids = [.. proposals.Where(p => p.ScopeLevel == level).Select(p => p.ScopeId).Distinct()];
            switch (level)
            {
                case ProposalScopeLevel.Country:
                    Dictionary<int, string> countries = await dbContext.Countries
                        .AsNoTracking()
                        .Where(c => ids.Contains(c.Id))
                        .ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken)
                        .ConfigureAwait(false);
                    foreach (var entry in countries) names[(level, entry.Key)] = entry.Value;
                    break;
                case ProposalScopeLevel.Voivodeship:
                    Dictionary<int, string> voivodeships = await dbContext.Voivodeships
                        .AsNoTracking()
                        .Where(v => ids.Contains(v.Id))
                        .ToDictionaryAsync(v => v.Id, v => v.Name, cancellationToken)
                        .ConfigureAwait(false);
                    foreach (var entry in voivodeships) names[(level, entry.Key)] = entry.Value;
                    break;
                case ProposalScopeLevel.District:
                    Dictionary<int, string> districts = await dbContext.Districts
                        .AsNoTracking()
                        .Where(d => ids.Contains(d.Id))
                        .ToDictionaryAsync(d => d.Id, d => d.Name, cancellationToken)
                        .ConfigureAwait(false);
                    foreach (var entry in districts) names[(level, entry.Key)] = entry.Value;
                    break;
                case ProposalScopeLevel.Commune:
                    Dictionary<int, string> communes = await dbContext.Communes
                        .AsNoTracking()
                        .Where(c => ids.Contains(c.Id))
                        .ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken)
                        .ConfigureAwait(false);
                    foreach (var entry in communes) names[(level, entry.Key)] = entry.Value;
                    break;
                case ProposalScopeLevel.City:
                    Dictionary<int, string> cities = await dbContext.Cities
                        .AsNoTracking()
                        .Where(c => ids.Contains(c.Id))
                        .ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken)
                        .ConfigureAwait(false);
                    foreach (var entry in cities) names[(level, entry.Key)] = entry.Value;
                    break;
                default:
                    foreach (int id in ids) names[(level, id)] = id.ToString(CultureInfo.InvariantCulture);
                    break;
            }
        }

        return names;
    }
}
