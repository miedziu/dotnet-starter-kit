using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Territories;
using FSH.Modules.Civic.Data;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Territories.GetCitiesByCommune;

public sealed class GetCitiesByCommuneQueryHandler(CivicDbContext dbContext)
    : IQueryHandler<GetCitiesByCommuneQuery, IReadOnlyList<CityDto>>
{
    public async ValueTask<IReadOnlyList<CityDto>> Handle(
        GetCitiesByCommuneQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        return await dbContext.Cities
            .AsNoTracking()
            .Where(c => c.CommuneCode == query.CommuneCode)
            .OrderBy(c => c.Name)
            .ThenBy(c => c.Id)
            .Select(c => new CityDto(c.Id, c.CommuneCode, c.Name, c.Kind))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
