using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Registration;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Profiles;
using FSH.Modules.Civic.Features.v1.Territories;
using Mediator;
using FSH.Framework.Core.Context;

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

        TerritorySelection selection = await TerritoryValidator
            .ValidateAsync(
                dbContext,
                command.VoivodeshipCode,
                command.DistrictCode,
                command.CommuneCode,
                command.CityCode,
                cancellationToken)
            .ConfigureAwait(false);

        profile.SetTerritory(
            command.VoivodeshipCode,
            command.DistrictCode,
            selection.CommuneCode,
            selection.CityCode,
            selection.District.ElectoralDistrictId);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return CivicProfileMapper.ToDto(profile, currentUser.GetUserId());
    }
}
