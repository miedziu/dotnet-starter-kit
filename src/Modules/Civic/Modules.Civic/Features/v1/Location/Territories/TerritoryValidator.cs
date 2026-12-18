using System.Net;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Territories;

/// <summary>Validated territory selection with the city auto-filled for single-city communes.</summary>
internal sealed record TerritorySelection(District District, int? CommuneCode, int? CityCode);

/// <summary>Shared TERC/SIMC territory validation for registration, address changes and proposal scopes.</summary>
internal static class TerritoryValidator
{
    public static async Task<TerritorySelection> ValidateAsync(
        CivicDbContext dbContext,
        int voivodeshipCode,
        int districtCode,
        int? communeCode,
        int? cityCode,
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

        if (!voivodeshipExists || district is null)
        {
            throw new CustomException(
                "Wybrane województwo i powiat nie tworzą prawidłowej jednostki TERC.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);
        }

        int? resolvedCity = cityCode;
        if (communeCode is { } requestedCommune)
        {
            bool communeMatches = await dbContext.Communes
                .AnyAsync(
                    c => c.Id == requestedCommune && c.DistrictCode == districtCode,
                    cancellationToken)
                .ConfigureAwait(false);
            if (!communeMatches)
            {
                throw new CustomException(
                    "Wybrana gmina nie należy do wybranego powiatu.",
                    (IEnumerable<string>?)null,
                    HttpStatusCode.BadRequest);
            }

            List<int> communeCities = await dbContext.Cities
                .AsNoTracking()
                .Where(c => c.CommuneCode == requestedCommune)
                .OrderBy(c => c.Id)
                .Select(c => c.Id)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            if (communeCities.Count == 1)
            {
                // A single-city commune is the unit: the city is filled in
                // automatically and is never chosen by the user.
                resolvedCity = communeCities[0];
            }
            else if (cityCode is { } requestedCity && !communeCities.Contains(requestedCity))
            {
                throw new CustomException(
                    "Wybrana miejscowość nie należy do wybranej gminy.",
                    (IEnumerable<string>?)null,
                    HttpStatusCode.BadRequest);
            }
        }
        else
        {
            if (cityCode is not null)
            {
                throw new CustomException(
                    "Wybór miejscowości wymaga wyboru gminy.",
                    (IEnumerable<string>?)null,
                    HttpStatusCode.BadRequest);
            }

            resolvedCity = null;
        }

        return new TerritorySelection(district, communeCode, resolvedCity);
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
            ProposalScopeLevel.City => await CityScopeExistsAsync(dbContext, scopeId, cancellationToken)
                .ConfigureAwait(false),
            _ => false,
        };

    /// <summary>
    /// City scopes exist only for multi-city communes; a single-city commune is
    /// represented by the commune itself.
    /// </summary>
    private static async Task<bool> CityScopeExistsAsync(
        CivicDbContext dbContext,
        int cityCode,
        CancellationToken cancellationToken)
    {
        int? communeCode = await dbContext.Cities
            .AsNoTracking()
            .Where(c => c.Id == cityCode)
            .Select(c => (int?)c.CommuneCode)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
        if (communeCode is null)
        {
            return false;
        }

        int cityCount = await dbContext.Cities
            .CountAsync(c => c.CommuneCode == communeCode, cancellationToken)
            .ConfigureAwait(false);
        return cityCount > 1;
    }
}
