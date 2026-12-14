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
        CivicUserProfile profile = await profileResolver
            .LoadTrackedProfileAsync(userId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new CustomException(
                "Dokończ rejestrację, aby kontynuować.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);

        if (!profile.IsRegistrationComplete)
        {
            throw new CustomException(
                "Dokończ rejestrację, aby kontynuować.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);
        }

        ElectionDefinition currentElection = CivicElections.CurrentAt(DateTimeOffset.UtcNow)
            ?? throw new CustomException(
                "Nie zaplanowano obecnie żadnych wyborów.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);

        Candidate candidate = await dbContext.Candidates
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == command.CandidateId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Nie znaleziono kandydata {command.CandidateId}.");

        if (!candidate.IsActive || candidate.ElectionId != currentElection.Id)
        {
            throw new NotFoundException($"Nie znaleziono kandydata {command.CandidateId}.");
        }

        if (profile.ElectoralDistrictId is null
            || candidate.ElectoralDistrictId != profile.ElectoralDistrictId.Value)
        {
            throw new ForbiddenException(
                "Punkty możesz oddać tylko na kandydata z własnego okręgu wyborczego.");
        }

        int userIntId = profile.Id;
        CandidateVote? existing = await dbContext.CandidateVotes
            .FirstOrDefaultAsync(
                v => v.ElectionId == currentElection.Id && v.UserIntId == userIntId,
                cancellationToken)
            .ConfigureAwait(false);

        bool wantsPublic = command.IsPublic ?? profile.CandidateVotesPublicByDefault;

        if (existing is null)
        {
            dbContext.CandidateVotes.Add(
                CandidateVote.Cast(currentElection.Id, userIntId, command.CandidateId, wantsPublic));
        }
        else if (existing.CandidateId != command.CandidateId || existing.IsPublic != wantsPublic)
        {
            VoteCooldown.EnsureCanChange(
                existing.UpdatedAtUtc ?? existing.CreatedAtUtc,
                DateTime.UtcNow);
            existing.MoveTo(command.CandidateId, wantsPublic);
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return await CivicPointsCalculator
            .BuildMyPointsAsync(dbContext, profileResolver, userId, cancellationToken)
            .ConfigureAwait(false);
    }
}
