using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Representatives;
using FSH.Modules.Civic.Data;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Representatives.GetRepresentativeById;

public sealed class GetRepresentativeByIdQueryHandler(CivicDbContext dbContext)
    : IQueryHandler<GetRepresentativeByIdQuery, RepresentativeDto>
{
    public async ValueTask<RepresentativeDto> Handle(
        GetRepresentativeByIdQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var row = await dbContext.Representatives
            .AsNoTracking()
            .Where(r => r.Id == query.RepresentativeId)
            .Select(r => new
            {
                r.Id,
                r.FullName,
                r.ElectoralDistrictId,
                r.Party,
                r.Bio,
                r.PhotoUrl,
                r.Email,
                r.IsActive,
                r.CreatedAtUtc,
            })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Representative {query.RepresentativeId} not found.");

        var district = await dbContext.ElectoralDistricts
            .AsNoTracking()
            .Where(d => d.Id == row.ElectoralDistrictId)
            .Select(d => new { d.Number, d.Name })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return new RepresentativeDto(
            row.Id,
            row.FullName,
            row.ElectoralDistrictId,
            district?.Number ?? 0,
            district?.Name ?? string.Empty,
            row.Party,
            row.Bio,
            row.PhotoUrl,
            row.Email,
            row.IsActive,
            row.CreatedAtUtc);
    }
}
