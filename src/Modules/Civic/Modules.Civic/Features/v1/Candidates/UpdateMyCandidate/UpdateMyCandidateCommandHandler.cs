using FSH.Framework.Core.Context;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Candidates;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Mediator;
using FSH.Modules.Civic.Features.v1.Profiles;

namespace FSH.Modules.Civic.Features.v1.Candidates.UpdateMyCandidate;

public sealed class UpdateMyCandidateCommandHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    ICivicProfileIntIdResolver profileResolver): ICommandHandler<UpdateMyCandidateCommand, CandidateDto>
{
    public async ValueTask<CandidateDto> Handle(
        UpdateMyCandidateCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        CivicUserProfile profile = await CandidateMine
            .LoadRegisteredProfileAsync(dbContext, profileResolver, currentUser, cancellationToken)
            .ConfigureAwait(false);
        ElectionDefinition election = CandidateMine.CurrentElectionOrThrow();
        Candidate candidate = await CandidateMine
            .LoadMineAsync(dbContext, profile, election.Id, includeDeleted: false, cancellationToken)
            .ConfigureAwait(false);

        candidate.Update(
            command.FullName,
            command.Party,
            command.Bio,
            command.PhotoUrl,
            command.Email,
            command.BodyMarkdown);
        await Proposals.TagSync.SyncCandidateTagsAsync(dbContext, candidate.Id, command.Tags, cancellationToken)
            .ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return await CandidateDtoFactory
            .ToDtoAsync(dbContext, candidate, profile.Id, cancellationToken)
            .ConfigureAwait(false);
    }
}
