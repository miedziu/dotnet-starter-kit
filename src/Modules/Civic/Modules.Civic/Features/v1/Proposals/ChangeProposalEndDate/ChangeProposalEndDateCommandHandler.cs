using System.Net;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Proposals;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Mediator;
using Microsoft.EntityFrameworkCore;
using FSH.Modules.Civic.Features.v1.Profiles;

namespace FSH.Modules.Civic.Features.v1.Proposals.ChangeProposalEndDate;

/// <summary>
/// The author's one retained privilege on their proposal: changing a Dated
/// proposal's end date in any state (also Moderators and Admins). A future
/// date reopens an ended proposal; a past date ends it.
/// </summary>
public sealed class ChangeProposalEndDateCommandHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    ICivicProfileIntIdResolver profileResolver): ICommandHandler<ChangeProposalEndDateCommand, ProposalDto>
{
    public async ValueTask<ProposalDto> Handle(
        ChangeProposalEndDateCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        Proposal proposal = await dbContext.Proposals
            .FirstOrDefaultAsync(p => p.Id == command.ProposalId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Proposal {command.ProposalId} not found.");

        if (proposal.ProposalType != ProposalType.Dated)
        {
            throw new CustomException(
                "A perpetual proposal has no end date to change.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);
        }

        CivicUserProfile? viewer = await ProposalModeration
            .LoadViewerAsync(dbContext, profileResolver, currentUser, tracked: false, cancellationToken)
            .ConfigureAwait(false);
        bool isAdmin = ProposalDtoFactory.IsAdmin(currentUser);
        bool isAuthor = viewer is not null && proposal.AuthorUserIntId == viewer.Id;

        if (!isAdmin && !isAuthor && !ProposalModeration.IsModerator(viewer))
        {
            throw new ForbiddenException("Only the author, a moderator or an admin can change the end date.");
        }

        proposal.ChangeEndDate(command.EndDateUtc);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return await ProposalDtoFactory
            .ToDtoAsync(dbContext, proposal, viewer, isAdmin, cancellationToken)
            .ConfigureAwait(false);
    }
}
