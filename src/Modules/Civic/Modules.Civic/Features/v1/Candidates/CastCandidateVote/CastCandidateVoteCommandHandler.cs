using System.Net;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Candidates;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Points;
using FSH.Modules.Civic.Features.v1.Profiles;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Candidates.CastCandidateVote;

public sealed class CastCandidateVoteCommandHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    ICivicProfileIntIdResolver profileResolver): ICommandHandler<CastCandidateVoteCommand, MyPointsDto>
{
    public async ValueTask<MyPointsDto> Handle(
        CastCandidateVoteCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        Guid userId = currentUser.GetUserId();
        ElectionDefinition currentElection = CivicElections.CurrentAt(DateTimeOffset.UtcNow)
            ?? throw new CustomException(
                "No election is currently scheduled.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);

        Candidate candidate = await dbContext.Candidates
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == command.CandidateId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Candidate {command.CandidateId} was not found.");

        if (!candidate.IsActive || candidate.ElectionId != currentElection.Id)
        {
            throw new NotFoundException($"Candidate {command.CandidateId} was not found.");
        }

        int userIntId = await profileResolver
            .ResolveRequiredAsync(userId, cancellationToken)
            .ConfigureAwait(false);

        CandidateVote? existing = await dbContext.CandidateVotes
            .FirstOrDefaultAsync(
                v => v.ElectionId == currentElection.Id && v.UserIntId == userIntId,
                cancellationToken)
            .ConfigureAwait(false);

        if (existing is null)
        {
            dbContext.CandidateVotes.Add(
                CandidateVote.Cast(currentElection.Id, userIntId, command.CandidateId));
        }
        else
        {
            existing.MoveTo(command.CandidateId);
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return await CivicPointsCalculator
            .BuildMyPointsAsync(dbContext, profileResolver, userId, cancellationToken)
            .ConfigureAwait(false);
    }
}
