using FSH.Framework.Core.Context;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Candidates;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Profiles;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Candidates.GetMyCandidate;

public sealed class GetMyCandidateQueryHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    ICivicProfileIntIdResolver profileResolver): IQueryHandler<GetMyCandidateQuery, CandidateDto?>
{
    public async ValueTask<CandidateDto?> Handle(
        GetMyCandidateQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        Guid userId = currentUser.GetUserId();
        int? userIntId = await profileResolver.ResolveAsync(
                userId,
                cancellationToken)
            .ConfigureAwait(false);
        if (userIntId is null)
        {
            return null;
        }

        ElectionDefinition? currentElection = CivicElections.CurrentAt(DateTimeOffset.UtcNow);
        if (currentElection is null)
        {
            return null;
        }

        Candidate? candidate = await dbContext.Candidates
            .AsNoTracking()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                c => c.UserIntId == userIntId.Value && c.ElectionId == currentElection.Id,
                cancellationToken)
            .ConfigureAwait(false);

        return candidate is null
            ? null
            : await CandidateDtoFactory
                .ToDtoAsync(dbContext, candidate, userIntId.Value, cancellationToken)
                .ConfigureAwait(false);
    }
}
