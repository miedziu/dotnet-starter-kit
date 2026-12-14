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

        return await dbContext.Communes
            .AsNoTracking()
            .Where(c => c.Id == query.Code)
            .Select(c => new CommuneDto(c.Id, c.DistrictCode, c.Name, c.Type))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Nie znaleziono gminy {query.Code}.");
    }
}
