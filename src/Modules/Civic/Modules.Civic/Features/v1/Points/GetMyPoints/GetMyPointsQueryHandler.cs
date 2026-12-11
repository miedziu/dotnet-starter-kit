using FSH.Framework.Core.Context;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Points;
using FSH.Modules.Civic.Data;
using Mediator;
using FSH.Modules.Civic.Features.v1.Profiles;

namespace FSH.Modules.Civic.Features.v1.Points.GetMyPoints;

public sealed class GetMyPointsQueryHandler(CivicDbContext dbContext, ICurrentUser currentUser, ICivicProfileIntIdResolver profileResolver): IQueryHandler<GetMyPointsQuery, MyPointsDto>
{
    public async ValueTask<MyPointsDto> Handle(
        GetMyPointsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        return await CivicPointsCalculator
            .BuildMyPointsAsync(dbContext, profileResolver, currentUser.GetUserId(), cancellationToken)
            .ConfigureAwait(false);
    }
}
