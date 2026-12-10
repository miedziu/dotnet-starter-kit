using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.ElectoralDistricts;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Features.v1.Candidates;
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

        string? currentElectionId = CivicElections.CurrentAt(DateTimeOffset.UtcNow)?.Id;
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
                dbContext.Candidates.Count(r => r.ElectoralDistrictId == d.Id && r.IsActive && r.ElectionId == currentElectionId)))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
