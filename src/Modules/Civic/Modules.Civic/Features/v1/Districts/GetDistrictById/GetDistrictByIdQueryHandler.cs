using FSH.Framework.Core.Exceptions;
using FSH.Framework.Shared.Persistence;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Districts;
using FSH.Modules.Civic.Data;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Districts.GetDistrictById;

public sealed class GetDistrictByIdQueryHandler(CivicDbContext dbContext)
    : IQueryHandler<GetDistrictByIdQuery, DistrictDto>
{
    public async ValueTask<DistrictDto> Handle(
        GetDistrictByIdQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var district = await dbContext.Districts
            .AsNoTracking()
            .Where(d => d.Id == query.DistrictId)
            .Select(d => new DistrictDto(
                d.Id,
                d.Number,
                d.Code,
                d.Name,
                d.SeatCity,
                dbContext.Representatives.Count(r => r.DistrictId == d.Id && r.IsActive)))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"District {query.DistrictId} not found.");

        return district;
    }
}
