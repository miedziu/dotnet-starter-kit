using FSH.Modules.Civic.Domain;

namespace FSH.Modules.Civic.Features.v1.Proposals;

/// <summary>Pure Territory-scope rules for proposals (never ElectoralDistrict-scoped).</summary>
internal static class ProposalScope
{
    public static ProposalScopeLevel ParseLevel(string scopeLevel)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scopeLevel);

        return scopeLevel.Trim().ToUpperInvariant() switch
        {
            "COUNTRY" => ProposalScopeLevel.Country,
            "VOIVODESHIP" => ProposalScopeLevel.Voivodeship,
            "DISTRICT" => ProposalScopeLevel.District,
            "COMMUNE" => ProposalScopeLevel.Commune,
            "CITY" => ProposalScopeLevel.City,
            _ => throw new ArgumentException($"Unknown proposal scope level '{scopeLevel}'.", nameof(scopeLevel)),
        };
    }

    public static string LevelName(ProposalScopeLevel level) => level.ToString();

    /// <summary>Whether a user belonging to the given territory codes may act on this scope.</summary>
    public static bool Includes(
        ProposalScopeLevel scopeLevel,
        int scopeId,
        int? voivodeshipCode,
        int? districtCode,
        int? communeCode,
        int? cityCode) =>
        scopeLevel switch
        {
            ProposalScopeLevel.Country => true,
            ProposalScopeLevel.Voivodeship => voivodeshipCode == scopeId,
            ProposalScopeLevel.District => districtCode == scopeId,
            ProposalScopeLevel.Commune => communeCode == scopeId,
            ProposalScopeLevel.City => cityCode == scopeId,
            _ => false,
        };

    public static bool Includes(Proposal proposal, CivicUserProfile? profile) =>
        profile is not null &&
        Includes(
            proposal.ScopeLevel,
            proposal.ScopeId,
            profile.VoivodeshipCode,
            profile.DistrictCode,
            profile.CommuneCode,
            profile.CityCode);
}
