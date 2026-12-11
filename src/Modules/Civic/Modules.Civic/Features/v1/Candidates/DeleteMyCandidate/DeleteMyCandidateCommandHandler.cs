using FSH.Framework.Core.Context;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Candidates;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Mediator;
using Microsoft.EntityFrameworkCore;
using FSH.Modules.Civic.Features.v1.Profiles;

namespace FSH.Modules.Civic.Features.v1.Candidates.DeleteMyCandidate;

public sealed class DeleteMyCandidateCommandHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    CandidateVoteNotifier notifier,
    ICivicProfileIntIdResolver profileResolver): ICommandHandler<DeleteMyCandidateCommand, CandidateDto>
{
    public async ValueTask<CandidateDto> Handle(
        DeleteMyCandidateCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        CivicUserProfile profile = await CandidateMine
            .LoadRegisteredProfileAsync(dbContext, profileResolver, currentUser, cancellationToken)
            .ConfigureAwait(false);
        ElectionDefinition election = CandidateMine.CurrentElectionOrThrow();
        CandidateMine.ThrowIfElectionEnded(election.Id);
        Candidate candidate = await CandidateMine
            .LoadMineAsync(dbContext, profile, election.Id, includeDeleted: false, cancellationToken)
            .ConfigureAwait(false);

        // Remove routes through the soft-delete interceptor; the row and its
        // votes are retained but hidden and uncounted.
        dbContext.Candidates.Remove(candidate);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await notifier.NotifyCandidateUnavailableAsync(
                candidate,
                "the candidate deleted their profile",
                cancellationToken)
            .ConfigureAwait(false);

        return await CandidateDtoFactory
            .ToDtoAsync(dbContext, candidate, profile.Id, cancellationToken)
            .ConfigureAwait(false);
    }
}
