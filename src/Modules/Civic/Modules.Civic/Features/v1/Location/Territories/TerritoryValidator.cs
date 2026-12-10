using System.Net;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Territories;

/// <summary>Shared TERC triple validation for registration, address changes and proposal scopes.</summary>
internal static class TerritoryValidator
{
    public static async Task<District> ValidateTripleAsync(
        CivicDbContext dbContext,
        int voivodeshipCode,
        int districtCode,
        int communeCode,
        CancellationToken cancellationToken)
    {
        bool voivodeshipExists = await dbContext.Voivodeships
            .AnyAsync(v => v.Id == voivodeshipCode, cancellationToken)
            .ConfigureAwait(false);

        District? district = await dbContext.Districts
            .AsNoTracking()
            .FirstOrDefaultAsync(
                d => d.Id == districtCode && d.VoivodeshipCode == voivodeshipCode,
                cancellationToken)
            .ConfigureAwait(false);

        bool communeMatches = await dbContext.Communes
            .AnyAsync(
                c => c.Id == communeCode && c.DistrictCode == districtCode,
                cancellationToken)
            .ConfigureAwait(false);

        if (!voivodeshipExists || district is null || !communeMatches)
        {
            throw new CustomException(
                "The selected voivodeship, district and commune do not form a valid TERC unit.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);
        }

        return district;
    }

    public static async Task<bool> ScopeExistsAsync(
        CivicDbContext dbContext,
        ProposalScopeLevel scopeLevel,
        int scopeId,
        CancellationToken cancellationToken) =>
        scopeLevel switch
        {
            ProposalScopeLevel.Country => await dbContext.Countries
                .AnyAsync(c => c.Id == scopeId, cancellationToken)
                .ConfigureAwait(false),
            ProposalScopeLevel.Voivodeship => await dbContext.Voivodeships
                .AnyAsync(v => v.Id == scopeId, cancellationToken)
                .ConfigureAwait(false),
            ProposalScopeLevel.District => await dbContext.Districts
                .AnyAsync(d => d.Id == scopeId, cancellationToken)
                .ConfigureAwait(false),
            ProposalScopeLevel.Commune => await dbContext.Communes
                .AnyAsync(c => c.Id == scopeId, cancellationToken)
                .ConfigureAwait(false),
            _ => false,
        };
}
