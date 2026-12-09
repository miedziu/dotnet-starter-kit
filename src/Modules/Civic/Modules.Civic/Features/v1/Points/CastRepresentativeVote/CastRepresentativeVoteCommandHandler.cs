using System.Net;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Points;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Profiles;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Points.CastRepresentativeVote;

public sealed class CastRepresentativeVoteCommandHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser)
    : ICommandHandler<CastRepresentativeVoteCommand, MyPointsDto>
{
    public async ValueTask<MyPointsDto> Handle(
        CastRepresentativeVoteCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        Guid userId = currentUser.GetUserId();

        bool exists = await dbContext.Representatives
            .AnyAsync(r => r.Id == command.RepresentativeId && r.IsActive, cancellationToken)
            .ConfigureAwait(false);
        if (!exists)
        {
            throw new NotFoundException($"Representative {command.RepresentativeId} was not found.");
        }

        int earned = await CivicPointsCalculator
            .GetEarnedPointsAsync(dbContext, userId, cancellationToken)
            .ConfigureAwait(false);
        if (earned <= 0)
        {
            throw new CustomException(
                "You have no points to spend. Invite people to earn referral points.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);
        }

        // Earned > 0 implies a civic profile exists, so resolution cannot fail here.
        int userIntId = await CivicProfileIntIdResolver
            .ResolveRequiredAsync(dbContext, userId, cancellationToken)
            .ConfigureAwait(false);
        RepresentativeVote? existing = await dbContext.RepresentativeVotes
            .FirstOrDefaultAsync(v => v.UserIntId == userIntId, cancellationToken)
            .ConfigureAwait(false);

        if (existing is null)
        {
            dbContext.RepresentativeVotes.Add(
                RepresentativeVote.Cast(userIntId, command.RepresentativeId));
        }
        else
        {
            existing.MoveTo(command.RepresentativeId);
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return await CivicPointsCalculator
            .BuildMyPointsAsync(dbContext, userId, cancellationToken)
            .ConfigureAwait(false);
    }
}
