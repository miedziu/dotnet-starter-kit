using System.Net;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Proposals;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Profiles;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Proposals.SetProposalApproval;

/// <summary>
/// Records or switches the caller's approval on a Pending proposal with their
/// current reputation as the snapshot weight (non-positive reputation records
/// a ghost vote counting zero). Then applies, in order, the net-Disapprove
/// penalty latch and the weighted publication threshold.
/// </summary>
public sealed class SetProposalApprovalCommandHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    ICivicProfileIntIdResolver profileResolver): ICommandHandler<SetProposalApprovalCommand, ProposalDto>
{
    public async ValueTask<ProposalDto> Handle(
        SetProposalApprovalCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        Proposal proposal = await dbContext.Proposals
            .FirstOrDefaultAsync(p => p.Id == command.ProposalId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Proposal {command.ProposalId} not found.");

        if (proposal.IsPublished)
        {
            throw new CustomException(
                "This proposal is already published.",
                (IEnumerable<string>?)null,
                HttpStatusCode.Conflict);
        }

        bool isAdmin = ProposalDtoFactory.IsAdmin(currentUser);
        CivicUserProfile? viewer = await ProposalModeration
            .LoadViewerAsync(dbContext, profileResolver, currentUser, tracked: false, cancellationToken)
            .ConfigureAwait(false);

        if (isAdmin)
        {
            proposal.PublishNow();
            await ProposalModeration.ApplyAcceptanceBonusAsync(dbContext, proposal, cancellationToken)
                .ConfigureAwait(false);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return await ProposalDtoFactory
                .ToDtoAsync(dbContext, proposal, viewer, isAdmin: true, cancellationToken)
                .ConfigureAwait(false);
        }

        Guid userId = currentUser.GetUserId();
        CivicUserProfile profile = await profileResolver
            .LoadTrackedProfileAsync(userId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new CustomException(
                "Complete registration before continuing.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);

        if (!profile.IsRegistrationComplete)
        {
            throw new CustomException(
                "Complete registration before continuing.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);
        }

        if (proposal.AuthorUserIntId == profile.Id)
        {
            throw new ForbiddenException("You cannot approve your own proposal.");
        }

        if (!ProposalScope.Includes(proposal, profile))
        {
            throw new ForbiddenException("You can only approve proposals in your own territory scope.");
        }

        int weight = Math.Max(0, (int)profile.Reputation);
        ProposalApproval? existing = await dbContext.ProposalApprovals
            .FirstOrDefaultAsync(
                a => a.ProposalId == proposal.Id && a.UserIntId == profile.Id,
                cancellationToken)
            .ConfigureAwait(false);

        if (existing is null)
        {
            dbContext.ProposalApprovals.Add(
                ProposalApproval.Cast(proposal.Id, profile.Id, command.Approve, weight));
        }
        else
        {
            existing.Change(command.Approve, weight);
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        List<ProposalApproval> records = await dbContext.ProposalApprovals
            .AsNoTracking()
            .Where(a => a.ProposalId == proposal.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        int approveWeight = records.Where(a => a.IsApprove).Sum(a => a.Weight);
        int approveCount = records.Count(a => a.IsApprove && a.Weight > 0);
        int disapproveCount = records.Count(a => !a.IsApprove && a.Weight > 0);
        int net = disapproveCount - approveCount;

        CivicUserProfile? author = proposal.AuthorUserIntId is { } authorIntId
            ? await dbContext.UserProfiles
                .FirstOrDefaultAsync(p => p.Id == authorIntId, cancellationToken)
                .ConfigureAwait(false)
            : null;

        if (net >= 3 && !proposal.PenaltyLatchActive)
        {
            author?.AdjustReputation(-1);
            proposal.SetPenaltyLatch(true);
        }
        else if (net <= 2 && proposal.PenaltyLatchActive)
        {
            proposal.SetPenaltyLatch(false);
        }

        if (!proposal.IsPublished
            && approveCount > 0
            && proposal.CreatorReputationWeight + approveWeight >= ProposalDtoFactory.PublicationThreshold)
        {
            proposal.PublishNow();
            await ProposalModeration.ApplyAcceptanceBonusAsync(dbContext, proposal, cancellationToken)
                .ConfigureAwait(false);
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return await ProposalDtoFactory
            .ToDtoAsync(dbContext, proposal, viewer, isAdmin: false, cancellationToken)
            .ConfigureAwait(false);
    }
}
