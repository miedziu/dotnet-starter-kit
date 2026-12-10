using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Domain;

namespace FSH.Modules.Civic.Features.v1.Profiles;

internal static class CivicProfileMapper
{
    public static CivicProfileDto ToDto(CivicUserProfile profile, DateTime? lastProposalCreatedAtUtc = null)
    {
        ArgumentNullException.ThrowIfNull(profile);

        DateTime now = DateTime.UtcNow;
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
            profile.Reputation,
            profile.AddressChangeCount,
            profile.LastAddressChangeDateUtc,
            AddressChangeEvaluator.BlockedUntil(profile, now),
            AddressChangeEvaluator.NextProposalAllowedAt(profile, lastProposalCreatedAtUtc, now));
    }
}
