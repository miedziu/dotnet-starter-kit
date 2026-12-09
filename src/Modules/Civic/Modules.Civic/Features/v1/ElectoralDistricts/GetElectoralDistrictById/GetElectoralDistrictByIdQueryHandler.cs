using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.ElectoralDistricts;
using FSH.Modules.Civic.Data;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.ElectoralDistricts.GetElectoralDistrictById;

public sealed class GetElectoralDistrictByIdQueryHandler(CivicDbContext dbContext)
    : IQueryHandler<GetElectoralDistrictByIdQuery, ElectoralDistrictDto>
{
    public async ValueTask<ElectoralDistrictDto> Handle(
        GetElectoralDistrictByIdQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        return await dbContext.ElectoralDistricts
            .AsNoTracking()
            .Where(d => d.Id == query.ElectoralDistrictId)
            .Select(d => new ElectoralDistrictDto(
                d.Id,
                d.Number,
                d.Code,
                d.Name,
                d.SeatCity,
                dbContext.Representatives.Count(r => r.ElectoralDistrictId == d.Id && r.IsActive)))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Electoral district {query.ElectoralDistrictId} not found.");
    }
}
