using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Candidates;

/// <summary>Maps Candidate entities to DTOs with district names and mine/ended flags resolved.</summary>
internal static class CandidateDtoFactory
{
    public static async Task<CandidateDto> ToDtoAsync(
        CivicDbContext dbContext,
        Candidate candidate,
        int? viewerUserIntId,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<CandidateDto> items = await ToDtoListAsync(
                dbContext,
                [candidate],
                viewerUserIntId,
                cancellationToken)
            .ConfigureAwait(false);
        return items[0];
    }

    public static async Task<IReadOnlyList<CandidateDto>> ToDtoListAsync(
        CivicDbContext dbContext,
        IReadOnlyList<Candidate> candidates,
        int? viewerUserIntId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(candidates);

        if (candidates.Count == 0)
        {
            return [];
        }

        List<Guid> districtIds = [.. candidates.Select(c => c.ElectoralDistrictId).Distinct()];
        Dictionary<Guid, (int Number, string Name)> districts = await dbContext.ElectoralDistricts
            .AsNoTracking()
            .Where(d => districtIds.Contains(d.Id))
            .Select(d => new { d.Id, d.Number, d.Name })
            .ToDictionaryAsync(d => d.Id, d => (d.Number, d.Name), cancellationToken)
            .ConfigureAwait(false);

        Dictionary<Guid, List<string>> tagsByCandidate = await Proposals.TagSync
            .CandidateTagsByCandidateAsync(
                dbContext,
                [.. candidates.Select(c => c.Id)],
                cancellationToken)
            .ConfigureAwait(false);

        DateTimeOffset now = DateTimeOffset.UtcNow;
        return [.. candidates.Select(candidate =>
        {
            districts.TryGetValue(candidate.ElectoralDistrictId, out var district);
            return new CandidateDto(
                candidate.Id,
                candidate.FullName,
                candidate.ElectoralDistrictId,
                district.Number,
                district.Name,
                candidate.Party,
                candidate.Bio,
                candidate.PhotoUrl,
                candidate.Email,
                candidate.IsActive,
                candidate.ElectionId,
                viewerUserIntId is not null && candidate.UserIntId == viewerUserIntId.Value,
                CivicElections.IsEnded(candidate.ElectionId, now),
                candidate.CreatedAtUtc,
                candidate.BodyMarkdown,
                tagsByCandidate.GetValueOrDefault(candidate.Id) ?? []);
        })];
    }
}
