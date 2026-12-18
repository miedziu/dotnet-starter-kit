using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Territories;
using FSH.Modules.Civic.Data;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Territories.GetCityByCode;

public sealed class GetCityByCodeQueryHandler(CivicDbContext dbContext)
    : IQueryHandler<GetCityByCodeQuery, CityDto>
{
    public async ValueTask<CityDto> Handle(
        GetCityByCodeQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        return await dbContext.Cities
            .AsNoTracking()
            .Where(c => c.Id == query.Code)
            .Select(c => new CityDto(c.Id, c.CommuneCode, c.Name, c.Kind))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Nie znaleziono miejscowości {query.Code}.");
    }
}
