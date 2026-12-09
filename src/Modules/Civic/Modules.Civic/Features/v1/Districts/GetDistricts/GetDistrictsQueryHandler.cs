using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Districts;
using FSH.Modules.Civic.Data;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Districts.GetDistricts;

public sealed class GetDistrictsQueryHandler(CivicDbContext dbContext)
    : IQueryHandler<GetDistrictsQuery, IReadOnlyList<DistrictDto>>
{
    public async ValueTask<IReadOnlyList<DistrictDto>> Handle(
        GetDistrictsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var districts = dbContext.Districts.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            string term = query.Search.Trim();
            districts = districts.Where(d =>
                EF.Functions.ILike(d.Name, $"%{term}%") ||
                EF.Functions.ILike(d.Code, $"%{term}%"));
        }

        var items = await districts
            .OrderBy(d => d.Number)
            .Select(d => new DistrictDto(
                d.Id,
                d.Number,
                d.Code,
                d.Name,
                d.SeatCity,
                dbContext.Representatives.Count(r => r.DistrictId == d.Id && r.IsActive)))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return items;
    }
}
