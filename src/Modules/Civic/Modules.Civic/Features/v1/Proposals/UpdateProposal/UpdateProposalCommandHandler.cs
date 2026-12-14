using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Proposals;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Mediator;
using Microsoft.EntityFrameworkCore;
using FSH.Modules.Civic.Features.v1.Profiles;

namespace FSH.Modules.Civic.Features.v1.Proposals.UpdateProposal;

/// <summary>
/// Meritocratic editing: Published proposals are editable only by Moderators
/// and Admins; Pending proposals by in-scope Registered users with positive
/// reputation. The creator has no special rights (even Pending at rep ≤ 0).
/// Scope is immutable; edits apply immediately with no re-approval.
/// </summary>
public sealed class UpdateProposalCommandHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    ICivicProfileIntIdResolver profileResolver): ICommandHandler<UpdateProposalCommand, ProposalDto>
{
    public async ValueTask<ProposalDto> Handle(
        UpdateProposalCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        Proposal proposal = await dbContext.Proposals
            .FirstOrDefaultAsync(p => p.Id == command.ProposalId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Nie znaleziono propozycji {command.ProposalId}.");

        CivicUserProfile? viewer = await ProposalModeration
            .LoadViewerAsync(dbContext, profileResolver, currentUser, tracked: false, cancellationToken)
            .ConfigureAwait(false);
        bool isAdmin = ProposalDtoFactory.IsAdmin(currentUser);

        bool canEdit = isAdmin
            || ProposalModeration.IsModerator(viewer)
            || (!proposal.IsPublished
                && viewer is not null
                && viewer.Reputation > 0
                && ProposalScope.Includes(proposal, viewer));

        if (!canEdit)
        {
            throw new ForbiddenException("Nie możesz edytować tej propozycji.");
        }

        static string NormalizeTitle(string title)
        {
            string joined = string.Join(
                ' ',
                title.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            return new string(joined.Select(char.ToLowerInvariant).ToArray());
        }

        string normalizedTitle = NormalizeTitle(command.Title);
        List<string> existingTitles = await dbContext.Proposals
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(p => p.Id != proposal.Id
                && p.ScopeLevel == proposal.ScopeLevel
                && p.ScopeId == proposal.ScopeId)
            .Select(p => p.Title)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        bool titleTaken = existingTitles.Any(t =>
            string.Equals(NormalizeTitle(t), normalizedTitle, StringComparison.Ordinal));
        if (titleTaken)
        {
            throw new CustomException(
                "W tym terytorium istnieje już propozycja o tym tytule.",
                (IEnumerable<string>?)null,
                System.Net.HttpStatusCode.Conflict);
        }

        proposal.Update(command.Title, command.Description, command.BodyMarkdown);
        await TagSync.SyncProposalTagsAsync(dbContext, proposal.Id, command.Tags, cancellationToken)
            .ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return await ProposalDtoFactory
            .ToDtoAsync(dbContext, proposal, viewer, isAdmin, cancellationToken)
            .ConfigureAwait(false);
    }
}
