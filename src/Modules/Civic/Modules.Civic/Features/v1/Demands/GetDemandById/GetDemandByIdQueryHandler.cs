using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Demands;
using FSH.Modules.Civic.Data;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Demands.GetDemandById;

public sealed class GetDemandByIdQueryHandler(CivicDbContext dbContext, ICurrentUser currentUser)
    : IQueryHandler<GetDemandByIdQuery, DemandDto>
{
    public async ValueTask<DemandDto> Handle(
        GetDemandByIdQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        Guid userId = currentUser.IsAuthenticated() ? currentUser.GetUserId() : Guid.Empty;

        return await dbContext.Demands
            .AsNoTracking()
            .Where(d => d.Id == query.DemandId)
            .Select(d => new DemandDto(
                d.Id,
                d.Title,
                d.Description,
                d.IsOpen,
                dbContext.DemandVotes.Count(v => v.DemandId == d.Id),
                userId != Guid.Empty &&
                    dbContext.DemandVotes.Any(v => v.DemandId == d.Id && v.UserId == userId),
                d.CreatedAtUtc))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Demand {query.DemandId} not found.");
    }
}
