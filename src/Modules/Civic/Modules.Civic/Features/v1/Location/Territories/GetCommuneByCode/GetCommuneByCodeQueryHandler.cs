using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Territories;
using FSH.Modules.Civic.Data;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Territories.GetCommuneByCode;

public sealed class GetCommuneByCodeQueryHandler(CivicDbContext dbContext)
    : IQueryHandler<GetCommuneByCodeQuery, CommuneDto>
{
    public async ValueTask<CommuneDto> Handle(
        GetCommuneByCodeQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var row = await dbContext.Communes
            .AsNoTracking()
            .Where(c => c.Id == query.Code)
            .Select(c => new
            {
                c.Id,
                c.DistrictCode,
                c.Name,
                c.Type,
                CityCount = dbContext.Cities.Count(city => city.CommuneCode == c.Id),
            })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Nie znaleziono gminy {query.Code}.");

        int sameNameCount = await dbContext.Communes
            .AsNoTracking()
            .CountAsync(
                c => c.DistrictCode == row.DistrictCode
                    && c.Name == row.Name
                    && dbContext.Cities.Any(city => city.CommuneCode == c.Id),
                cancellationToken)
            .ConfigureAwait(false);

        return new CommuneDto(
            row.Id,
            row.DistrictCode,
            CommuneLabels.Format(row.Name, row.Type, sameNameCount > 1),
            row.Type,
            row.CityCount);
    }
}
