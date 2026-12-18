using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Domain;

namespace FSH.Modules.Civic.Features.v1.Profiles;

internal static class CivicProfileMapper
{
    public static CivicProfileDto ToDto(CivicUserProfile profile, Guid userId, DateTime? lastProposalCreatedAtUtc = null)
    {
        ArgumentNullException.ThrowIfNull(profile);

        DateTime now = DateTime.UtcNow;
        return new CivicProfileDto(
            userId,
            profile.UserName,
            profile.DisplayName,
            profile.FirstName,
            profile.LastName,
            profile.IsRegistrationComplete,
            profile.VoivodeshipCode,
            profile.DistrictCode,
            profile.CommuneCode,
            profile.CityCode,
            profile.ElectoralDistrictId,
            profile.Reputation,
            profile.AddressChangeCount,
            profile.LastAddressChangeDateUtc,
            AddressChangeEvaluator.BlockedUntil(profile, now),
            AddressChangeEvaluator.NextProposalAllowedAt(profile, lastProposalCreatedAtUtc, now),
            profile.ProposalVotesPublicByDefault,
            profile.CandidateVotesPublicByDefault,
            profile.DeletionRequestedAtUtc);
    }
}
