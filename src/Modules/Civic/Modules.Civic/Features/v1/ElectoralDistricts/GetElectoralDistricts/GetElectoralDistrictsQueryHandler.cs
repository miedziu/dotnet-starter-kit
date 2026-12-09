using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.ElectoralDistricts;
using FSH.Modules.Civic.Data;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.ElectoralDistricts.GetElectoralDistricts;

public sealed class GetElectoralDistrictsQueryHandler(CivicDbContext dbContext)
    : IQueryHandler<GetElectoralDistrictsQuery, IReadOnlyList<ElectoralDistrictDto>>
{
    public async ValueTask<IReadOnlyList<ElectoralDistrictDto>> Handle(
        GetElectoralDistrictsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var districts = dbContext.ElectoralDistricts.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            string term = query.Search.Trim();
            districts = districts.Where(d =>
                EF.Functions.ILike(d.Name, $"%{term}%") ||
                EF.Functions.ILike(d.Code, $"%{term}%"));
        }

        return await districts
            .OrderBy(d => d.Number)
            .Select(d => new ElectoralDistrictDto(
                d.Id,
                d.Number,
                d.Code,
                d.Name,
                d.SeatCity,
                dbContext.Representatives.Count(r => r.ElectoralDistrictId == d.Id && r.IsActive)))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
