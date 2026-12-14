using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Candidates;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Profiles;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Candidates.GetCandidateById;

public sealed class GetCandidateByIdQueryHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    ICivicProfileIntIdResolver profileResolver): IQueryHandler<GetCandidateByIdQuery, CandidateDto>
{
    public async ValueTask<CandidateDto> Handle(
        GetCandidateByIdQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        Candidate candidate = await dbContext.Candidates
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == query.CandidateId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Nie znaleziono kandydata {query.CandidateId}.");

        int? viewerUserIntId = currentUser.IsAuthenticated()
            ? await profileResolver.ResolveAsync(
                    currentUser.GetUserId(),
                    cancellationToken)
                .ConfigureAwait(false)
            : null;

        // ADR-0008: during the erasure grace period the candidacy is hidden
        // from everyone but its owner.
        if (viewerUserIntId != candidate.UserIntId)
        {
            bool ownerPendingErasure = await dbContext.UserProfiles
                .AsNoTracking()
                .AnyAsync(p => p.Id == candidate.UserIntId && p.DeletionRequestedAtUtc != null, cancellationToken)
                .ConfigureAwait(false);
            if (ownerPendingErasure)
            {
                throw new NotFoundException($"Nie znaleziono kandydata {query.CandidateId}.");
            }
        }

        return await CandidateDtoFactory
            .ToDtoAsync(dbContext, candidate, viewerUserIntId, cancellationToken)
            .ConfigureAwait(false);
    }
}
