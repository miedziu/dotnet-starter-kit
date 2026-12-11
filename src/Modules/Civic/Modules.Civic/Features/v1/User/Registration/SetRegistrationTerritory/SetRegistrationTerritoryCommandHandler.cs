using System.Net;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Registration;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Profiles;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Registration.SetRegistrationTerritory;

public sealed class SetRegistrationTerritoryCommandHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    ICivicProfileIntIdResolver profileResolver): ICommandHandler<SetRegistrationTerritoryCommand, CivicProfileDto>
{
    public async ValueTask<CivicProfileDto> Handle(
        SetRegistrationTerritoryCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        CivicUserProfile profile = await RegistrationGuard
            .LoadAsync(profileResolver, currentUser, command.RegistrationToken, cancellationToken)
            .ConfigureAwait(false);

        bool voivodeshipExists = await dbContext.Voivodeships
            .AnyAsync(v => v.Id == command.VoivodeshipCode, cancellationToken)
            .ConfigureAwait(false);

        District? district = await dbContext.Districts
            .AsNoTracking()
            .FirstOrDefaultAsync(
                d => d.Id == command.DistrictCode && d.VoivodeshipCode == command.VoivodeshipCode,
                cancellationToken)
            .ConfigureAwait(false);

        bool communeMatches = await dbContext.Communes
            .AnyAsync(
                c => c.Id == command.CommuneCode && c.DistrictCode == command.DistrictCode,
                cancellationToken)
            .ConfigureAwait(false);

        if (!voivodeshipExists || district is null || !communeMatches)
        {
            throw new CustomException(
                "The selected voivodeship, district and commune do not form a valid TERC unit.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);
        }

        profile.SetTerritory(
            command.VoivodeshipCode,
            command.DistrictCode,
            command.CommuneCode,
            district.ElectoralDistrictId);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return CivicProfileMapper.ToDto(profile, currentUser.GetUserId());
    }
}
