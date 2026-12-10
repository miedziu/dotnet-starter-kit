using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Territories;
using FSH.Modules.Civic.Data;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Territories.GetCountries;

public sealed class GetCountriesQueryHandler(CivicDbContext dbContext)
    : IQueryHandler<GetCountriesQuery, IReadOnlyList<CountryDto>>
{
    public async ValueTask<IReadOnlyList<CountryDto>> Handle(
        GetCountriesQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        return await dbContext.Countries
            .AsNoTracking()
            .OrderBy(c => c.Id)
            .Select(c => new CountryDto(c.Id, c.Name))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
