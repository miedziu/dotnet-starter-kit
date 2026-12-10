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

        // TERC decomposes an urban-rural gmina into its city (rodz 4) and rural
        // area (rodz 5) rows. Those are parts of a gmina, not separate units, so
        // the pickers list only the primary gmina rows (types 1-3).
        return await dbContext.Communes
            .AsNoTracking()
            .Where(c => c.DistrictCode == query.DistrictCode && c.Type <= 3)
            .OrderBy(c => c.Name)
            .Select(c => new CommuneDto(c.Id, c.DistrictCode, c.Name, c.Type))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
