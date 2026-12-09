using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Proposals;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Features.v1.Profiles;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Proposals.GetProposalById;

public sealed class GetProposalByIdQueryHandler(CivicDbContext dbContext, ICurrentUser currentUser)
    : IQueryHandler<GetProposalByIdQuery, ProposalDto>
{
    public async ValueTask<ProposalDto> Handle(
        GetProposalByIdQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        Guid userId = currentUser.IsAuthenticated() ? currentUser.GetUserId() : Guid.Empty;
        int? viewerIntId = userId == Guid.Empty
            ? null
            : await CivicProfileIntIdResolver.ResolveAsync(dbContext, userId, cancellationToken)
                .ConfigureAwait(false);
        int viewerUserIntIdForQuery = viewerIntId ?? 0;

        return await dbContext.Proposals
            .AsNoTracking()
            .Where(d => d.Id == query.ProposalId)
            .Select(d => new ProposalDto(
                d.Id,
                d.Title,
                d.Description,
                d.IsOpen,
                dbContext.ProposalVotes.Count(v => v.ProposalId == d.Id),
                viewerUserIntIdForQuery != 0 &&
                    dbContext.ProposalVotes.Any(v => v.ProposalId == d.Id && v.UserIntId == viewerUserIntIdForQuery),
                d.CreatedAtUtc))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Proposal {query.ProposalId} not found.");
    }
}
