using FSH.Framework.Core.Context;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Candidates;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Mediator;
using FSH.Modules.Civic.Features.v1.Profiles;

namespace FSH.Modules.Civic.Features.v1.Candidates.ReactivateMyCandidate;

public sealed class ReactivateMyCandidateCommandHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    ICivicProfileIntIdResolver profileResolver): ICommandHandler<ReactivateMyCandidateCommand, CandidateDto>
{
    public async ValueTask<CandidateDto> Handle(
        ReactivateMyCandidateCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        CivicUserProfile profile = await CandidateMine
            .LoadRegisteredProfileAsync(dbContext, profileResolver, currentUser, cancellationToken)
            .ConfigureAwait(false);
        ElectionDefinition election = CandidateMine.CurrentElectionOrThrow();
        CandidateMine.ThrowIfElectionEnded(election.Id);
        Candidate candidate = await CandidateMine
            .LoadMineAsync(dbContext, profile, election.Id, includeDeleted: true, cancellationToken)
            .ConfigureAwait(false);

        candidate.Reactivate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return await CandidateDtoFactory
            .ToDtoAsync(dbContext, candidate, profile.Id, cancellationToken)
            .ConfigureAwait(false);
    }
}
