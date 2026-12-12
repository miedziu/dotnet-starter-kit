using System.Net;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.v1.Candidates;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Profiles;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Candidates.CreateCandidate;

/// <summary>
/// Creates the caller's own candidate profile for the current election. The
/// district is derived from the caller's territory (admins cannot create
/// profiles for other people, and nobody can create one for themselves before
/// completing registration). With CastVoteOnMe (default) the caller's
/// CandidateVote moves to the new profile in the same save.
/// </summary>
public sealed class CreateCandidateCommandHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    ICivicProfileIntIdResolver profileResolver): ICommandHandler<CreateCandidateCommand, Guid>
{
    public async ValueTask<Guid> Handle(
        CreateCandidateCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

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

        ElectionDefinition currentElection = CivicElections.CurrentAt(DateTimeOffset.UtcNow)
            ?? throw new CustomException(
                "No election is currently scheduled.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);

        bool alreadyExists = await dbContext.Candidates
            .AsNoTracking()
            .IgnoreQueryFilters()
            .AnyAsync(
                c => c.UserIntId == profile.Id && c.ElectionId == currentElection.Id,
                cancellationToken)
            .ConfigureAwait(false);
        if (alreadyExists)
        {
            throw new CustomException(
                "You already have a candidate profile for this election.",
                (IEnumerable<string>?)null,
                HttpStatusCode.Conflict);
        }

        Guid electoralDistrictId = profile.ElectoralDistrictId
            ?? throw new CustomException(
                "Your territory does not resolve to an electoral district yet.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);

        var candidate = Candidate.Register(
            command.FullName,
            electoralDistrictId,
            currentElection.Id,
            profile.Id,
            command.Party,
            command.Bio,
            command.PhotoUrl,
            command.Email,
            command.BodyMarkdown);

        dbContext.Candidates.Add(candidate);

        await Proposals.TagSync.SyncCandidateTagsAsync(dbContext, candidate.Id, command.Tags, cancellationToken)
            .ConfigureAwait(false);

        if (command.CastVoteOnMe)
        {
            CandidateVote? existingVote = await dbContext.CandidateVotes
                .FirstOrDefaultAsync(
                    v => v.ElectionId == currentElection.Id && v.UserIntId == profile.Id,
                    cancellationToken)
                .ConfigureAwait(false);

            if (existingVote is null)
            {
                dbContext.CandidateVotes.Add(
                    CandidateVote.Cast(
                        currentElection.Id,
                        profile.Id,
                        candidate.Id,
                        profile.CandidateVotesPublicByDefault));
            }
            else
            {
                existingVote.MoveTo(candidate.Id, profile.CandidateVotesPublicByDefault);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return candidate.Id;
    }
}
