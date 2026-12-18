using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Territories;
using FSH.Modules.Civic.Data;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Territories.GetCommunesByDistrict;

public sealed class GetCommunesByDistrictQueryHandler(CivicDbContext dbContext)
    : IQueryHandler<GetCommunesByDistrictQuery, IReadOnlyList<CommuneDto>>
{
    public async ValueTask<IReadOnlyList<CommuneDto>> Handle(
        GetCommunesByDistrictQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        // A commune is offered only when it contains at least one SIMC city-level
        // locality. TERC's aggregate urban-rural row (RODZ=3) has no localities, so
        // the pickers show its RODZ=4/5 parts instead.
        var rows = await dbContext.Communes
            .AsNoTracking()
            .Where(c => c.DistrictCode == query.DistrictCode
                && dbContext.Cities.Any(city => city.CommuneCode == c.Id))
            .OrderBy(c => c.Name)
            .ThenBy(c => c.Id)
            .Select(c => new
            {
                c.Id,
                c.DistrictCode,
                c.Name,
                c.Type,
                CityCount = dbContext.Cities.Count(city => city.CommuneCode == c.Id),
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        // Two communes in the same powiat can share a name (for example the town
        // and the rural area of an urban-rural commune); only those get the TERC
        // type in parentheses.
        HashSet<string> duplicateNames = [.. rows
            .GroupBy(r => r.Name, StringComparer.Ordinal)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)];

        return
        [
            .. rows.Select(r => new CommuneDto(
                r.Id,
                r.DistrictCode,
                CommuneLabels.Format(r.Name, r.Type, duplicateNames.Contains(r.Name)),
                r.Type,
                r.CityCount)),
        ];
    }
}
