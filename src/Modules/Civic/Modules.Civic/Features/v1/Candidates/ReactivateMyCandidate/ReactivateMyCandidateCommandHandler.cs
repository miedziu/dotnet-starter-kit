using FSH.Framework.Core.Context;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Candidates;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Mediator;

namespace FSH.Modules.Civic.Features.v1.Candidates.ReactivateMyCandidate;

public sealed class ReactivateMyCandidateCommandHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser)
    : ICommandHandler<ReactivateMyCandidateCommand, CandidateDto>
{
    public async ValueTask<CandidateDto> Handle(
        ReactivateMyCandidateCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        CivicUserProfile profile = await CandidateMine
            .LoadRegisteredProfileAsync(dbContext, currentUser, cancellationToken)
            .ConfigureAwait(false);
        ElectionDefinition election = CandidateMine.CurrentElectionOrThrow();
        CandidateMine.ThrowIfElectionEnded(election.Id);
        Candidate candidate = await CandidateMine
            .LoadMineAsync(dbContext, profile, election.Id, includeDeleted: true, cancellationToken)
            .ConfigureAwait(false);

        candidate.Reactivate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return await CandidateDtoFactory
            .ToDtoAsync(dbContext, candidate, profile.IntId, cancellationToken)
            .ConfigureAwait(false);
    }
}
