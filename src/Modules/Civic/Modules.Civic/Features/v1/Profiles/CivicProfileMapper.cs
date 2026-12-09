using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Domain;

namespace FSH.Modules.Civic.Features.v1.Profiles;

internal static class CivicProfileMapper
{
    public static CivicProfileDto ToDto(CivicUserProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        return new CivicProfileDto(
            profile.Id,
            profile.UserName,
            profile.DisplayName,
            profile.FirstName,
            profile.LastName,
            profile.IsRegistrationComplete,
            profile.VoivodeshipCode,
            profile.DistrictCode,
            profile.CommuneCode,
            profile.ElectoralDistrictId,
            profile.IsRegistrationComplete ? profile.UserName : null);
    }
}
