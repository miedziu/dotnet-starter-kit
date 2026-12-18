using FSH.Framework.Core.Context;
using FSH.Framework.Shared.Constants;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Profiles;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Chats;

/// <summary>Resolved room metadata plus the caller's post rights.</summary>
public sealed record ChatRoomContext(
    string Key,
    string Kind,
    string Id,
    string Name,
    bool CanPost,
    Guid UserId,
    string AuthorName,
    int UserIntId = 0);

/// <summary>
/// Turns a <c>(kind, id)</c> route pair into a concrete room. Reading is public;
/// posting is limited to admins and to the caller's own voivodeship, powiat,
/// commune, city (multi-city communes only) and electoral district.
/// </summary>
public sealed class CivicChatRoomResolver(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    ICivicProfileIntIdResolver profileResolver)
{
    public static readonly string[] Kinds = ["voivodeship", "district", "commune", "city", "electoral"];

    public async Task<ChatRoomContext?> ResolveAsync(
        string kind,
        string id,
        CancellationToken cancellationToken)
    {
        string candidateKind = (kind ?? string.Empty).Trim();
        string? normalizedKind = Kinds.FirstOrDefault(
            k => string.Equals(k, candidateKind, StringComparison.OrdinalIgnoreCase));
        string normalizedId = (id ?? string.Empty).Trim();
        if (normalizedKind is null || normalizedId.Length == 0)
        {
            return null;
        }

        Guid userId = currentUser.GetUserId();
        string? authorName = null;
        int? voivodeshipCode = null;
        int? districtCode = null;
        int? communeCode = null;
        int? cityCode = null;
        Guid? electoralDistrictId = null;
        bool isRegistrationComplete = false;
        int userIntId = 0;

        if (userId != Guid.Empty)
        {
            var profile = await profileResolver
                .LoadProfileAsync(userId, cancellationToken)
                .ConfigureAwait(false);

            if (profile is not null)
            {
                authorName = profile.DisplayName ?? profile.UserName;
                isRegistrationComplete = profile.IsRegistrationComplete;
                voivodeshipCode = profile.VoivodeshipCode;
                districtCode = profile.DistrictCode;
                communeCode = profile.CommuneCode;
                cityCode = profile.CityCode;
                electoralDistrictId = profile.ElectoralDistrictId;
                userIntId = profile.Id;
            }
        }

        authorName ??= currentUser.Name ?? currentUser.GetUserEmail() ?? "Użytkownik";

        string key = $"{normalizedKind}:{normalizedId}";
        string name;
        bool isOwnUnit = false;

        switch (normalizedKind)
        {
            case "voivodeship":
            {
                if (!int.TryParse(normalizedId, out int code)) return null;
                name = await dbContext.Voivodeships
                        .AsNoTracking()
                        .Where(v => v.Id == code)
                        .Select(v => v.Name)
                        .FirstOrDefaultAsync(cancellationToken)
                        .ConfigureAwait(false)
                    ?? $"Województwo {code}";
                isOwnUnit = voivodeshipCode == code;
                break;
            }

            case "district":
            {
                if (!int.TryParse(normalizedId, out int code)) return null;
                name = await dbContext.Districts
                        .AsNoTracking()
                        .Where(d => d.Id == code)
                        .Select(d => d.Name)
                        .FirstOrDefaultAsync(cancellationToken)
                        .ConfigureAwait(false)
                    ?? $"Powiat {code}";
                isOwnUnit = districtCode == code;
                break;
            }

            case "commune":
            {
                if (!int.TryParse(normalizedId, out int code)) return null;
                name = await dbContext.Communes
                        .AsNoTracking()
                        .Where(c => c.Id == code)
                        .Select(c => c.Name)
                        .FirstOrDefaultAsync(cancellationToken)
                        .ConfigureAwait(false)
                    ?? $"Gmina {code}";
                isOwnUnit = communeCode == code;
                break;
            }

            case "city":
            {
                if (!int.TryParse(normalizedId, out int code)) return null;
                City? city = await dbContext.Cities
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Id == code, cancellationToken)
                    .ConfigureAwait(false);
                name = city?.Name ?? $"Miejscowość {code}";
                bool multiCity = city is not null
                    && await dbContext.Cities
                        .AnyAsync(
                            c => c.CommuneCode == city.CommuneCode && c.Id != city.Id,
                            cancellationToken)
                        .ConfigureAwait(false);
                isOwnUnit = multiCity && cityCode == code;
                break;
            }

            default:
            {
                if (!Guid.TryParse(normalizedId, out Guid idGuid)) return null;
                name = await dbContext.ElectoralDistricts
                        .AsNoTracking()
                        .Where(d => d.Id == idGuid)
                        .Select(d => d.Name)
                        .FirstOrDefaultAsync(cancellationToken)
                        .ConfigureAwait(false)
                    ?? "Okręg wyborczy";
                isOwnUnit = electoralDistrictId == idGuid;
                break;
            }
        }

        bool isAdmin = userId != Guid.Empty && currentUser.IsInRole(RoleConstants.Admin);
        // Posting is a Registered-user act: a completed registration in the
        // room's own unit (admins bypass, as before).
        bool canPost = userId != Guid.Empty && (isAdmin || (isRegistrationComplete && isOwnUnit));

        return new ChatRoomContext(key, normalizedKind, normalizedId, name, canPost, userId, authorName, userIntId);
    }
}
