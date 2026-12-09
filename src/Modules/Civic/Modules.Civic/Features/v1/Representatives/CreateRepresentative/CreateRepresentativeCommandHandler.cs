using System.Net;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.v1.Representatives;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Representatives.CreateRepresentative;

public sealed class CreateRepresentativeCommandHandler(CivicDbContext dbContext)
    : ICommandHandler<CreateRepresentativeCommand, Guid>
{
    public async ValueTask<Guid> Handle(
        CreateRepresentativeCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        bool districtExists = await dbContext.Districts
            .AnyAsync(d => d.Id == command.DistrictId, cancellationToken)
            .ConfigureAwait(false);
        if (!districtExists)
        {
            throw new CustomException(
                $"District {command.DistrictId} does not exist.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);
        }

        var representative = Representative.Register(
            command.FullName,
            command.DistrictId,
            command.Party,
            command.Bio,
            command.PhotoUrl,
            command.Email);

        dbContext.Representatives.Add(representative);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return representative.Id;
    }
}
