using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Profiles;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Points;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Profiles.GetPublicUserProfile;

/// <summary>
/// Public profile by handle. Exposes only basic data and publicly attributed
/// votes; private votes appear as counts and candidate sentiment (anonymous
/// by design, ADR-0006) only as Like/Dislike totals. Incomplete registrations
/// and erasure tombstones are indistinguishable from unknown handles (404).
/// </summary>
public sealed class GetPublicUserProfileQueryHandler(
    CivicDbContext dbContext)
    : IQueryHandler<GetPublicUserProfileQuery, PublicUserProfileDto>
{
    public async ValueTask<PublicUserProfileDto> Handle(
        GetPublicUserProfileQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        string handle = query.UserName?.Trim() ?? string.Empty;

        // ILike follows the module convention for handle matching; the exact
        // in-memory check keeps '_' in a handle from matching another user.
        List<CivicUserProfile> matches = await dbContext.UserProfiles
            .AsNoTracking()
            .Where(p => p.UserName != null && EF.Functions.ILike(p.UserName, handle))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        CivicUserProfile profile = matches.FirstOrDefault(
                p => string.Equals(p.UserName, handle, StringComparison.OrdinalIgnoreCase))
            ?? throw new NotFoundException($"Nie znaleziono użytkownika {handle}.");

        if (!profile.IsRegistrationComplete || profile.IsErasedTombstone || profile.UserName is null)
        {
            throw new NotFoundException($"Nie znaleziono użytkownika {handle}.");
        }

        string? voivodeshipName = profile.VoivodeshipCode is { } voivodeshipCode
            ? await dbContext.Voivodeships.AsNoTracking()
                .Where(v => v.Id == voivodeshipCode)
                .Select(v => v.Name)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false)
            : null;

        string? districtName = profile.DistrictCode is { } districtCode
            ? await dbContext.Districts.AsNoTracking()
                .Where(d => d.Id == districtCode)
                .Select(d => d.Name)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false)
            : null;

        string? communeName = profile.CommuneCode is { } communeCode
            ? await dbContext.Communes.AsNoTracking()
                .Where(c => c.Id == communeCode)
                .Select(c => c.Name)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false)
            : null;

        var electoralDistrict = profile.ElectoralDistrictId is { } electoralDistrictId
            ? await dbContext.ElectoralDistricts.AsNoTracking()
                .Where(d => d.Id == electoralDistrictId)
                .Select(d => new { d.Name, d.Code })
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false)
            : null;

        var ownCandidate = await dbContext.Candidates
            .AsNoTracking()
            .Where(c => c.UserIntId == profile.Id && c.IsActive)
            .OrderByDescending(c => c.CreatedAtUtc)
            .Select(c => new { c.Id, c.FullName })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        List<ProposalVote> proposalVoteRows = await dbContext.ProposalVotes
            .AsNoTracking()
            .Where(v => v.UserIntId == profile.Id)
            .OrderByDescending(v => v.CreatedAtUtc)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        int proposalVotesPublic = proposalVoteRows.Count(v => v.IsPublic);

        List<PublicProposalVoteDto> publicProposalVotes = [];
        List<ProposalVote> publicProposalRows = [.. proposalVoteRows.Where(v => v.IsPublic)];
        if (publicProposalRows.Count > 0)
        {
            List<Guid> proposalIds = [.. publicProposalRows.Select(v => v.ProposalId).Distinct()];
            Dictionary<Guid, (string Title, ProposalScopeLevel ScopeLevel)> proposals =
                await dbContext.Proposals.AsNoTracking()
                    .Where(p => proposalIds.Contains(p.Id) && p.IsPublished)
                    .Select(p => new { p.Id, p.Title, p.ScopeLevel })
                    .ToDictionaryAsync(
                        x => x.Id,
                        x => (x.Title, x.ScopeLevel),
                        cancellationToken)
                    .ConfigureAwait(false);

            publicProposalVotes =
            [
                .. publicProposalRows
                    .Where(v => proposals.ContainsKey(v.ProposalId))
                    .Select(v => new PublicProposalVoteDto(
                        v.ProposalId,
                        proposals[v.ProposalId].Title,
                        proposals[v.ProposalId].ScopeLevel.ToString(),
                        v.CreatedAtUtc)),
            ];
        }

        List<CandidateVote> candidateVoteRows = await dbContext.CandidateVotes
            .AsNoTracking()
            .Where(v => v.UserIntId == profile.Id)
            .OrderByDescending(v => v.CreatedAtUtc)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        int candidateVotesPublic = candidateVoteRows.Count(v => v.IsPublic);

        List<PublicCandidateVoteDto> publicCandidateVotes = [];
        List<CandidateVote> publicCandidateRows = [.. candidateVoteRows.Where(v => v.IsPublic)];
        if (publicCandidateRows.Count > 0)
        {
            List<Guid> candidateIds = [.. publicCandidateRows.Select(v => v.CandidateId).Distinct()];
            Dictionary<Guid, (string FullName, bool IsCounted)> candidates =
                (await dbContext.Candidates.AsNoTracking()
                    .IgnoreQueryFilters()
                    .Where(c => candidateIds.Contains(c.Id))
                    .Select(c => new { c.Id, c.FullName, c.IsActive, c.IsDeleted })
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false))
                .Where(c => !c.IsDeleted)
                .ToDictionary(
                    x => x.Id,
                    x => (x.FullName, x.IsActive && !x.IsDeleted));

            int referralValue = await CivicPointsCalculator
                .GetReferralPointValueAsync(dbContext, cancellationToken)
                .ConfigureAwait(false);
            int points = await CivicPointsCalculator.GetTotalPointsForVoterAsync(
                dbContext, profile.Id, referralValue, cancellationToken)
                .ConfigureAwait(false);

            publicCandidateVotes =
            [
                .. publicCandidateRows
                    .Where(v => candidates.ContainsKey(v.CandidateId))
                    .Select(v => new PublicCandidateVoteDto(
                        v.CandidateId,
                        candidates[v.CandidateId].FullName,
                        v.ElectionId,
                        candidates[v.CandidateId].IsCounted ? points : 0,
                        candidates[v.CandidateId].IsCounted,
                        v.CreatedAtUtc)),
            ];
        }

        int sentimentLikes = await dbContext.CandidateSentimentVotes
            .AsNoTracking()
            .CountAsync(
                s => s.UserIntId == profile.Id && s.Sentiment == CandidateSentiment.Like,
                cancellationToken)
            .ConfigureAwait(false);

        int sentimentDislikes = await dbContext.CandidateSentimentVotes
            .AsNoTracking()
            .CountAsync(
                s => s.UserIntId == profile.Id && s.Sentiment == CandidateSentiment.Dislike,
                cancellationToken)
            .ConfigureAwait(false);

        return new PublicUserProfileDto(
            profile.UserName,
            profile.DisplayName,
            profile.CreatedAtUtc,
            profile.RegistrationCompletedAtUtc,
            profile.Reputation,
            profile.IsModerator,
            voivodeshipName,
            districtName,
            communeName,
            electoralDistrict?.Name,
            electoralDistrict?.Code,
            ownCandidate?.Id,
            ownCandidate?.FullName,
            proposalVoteRows.Count,
            proposalVotesPublic,
            proposalVoteRows.Count - proposalVotesPublic,
            candidateVoteRows.Count,
            candidateVotesPublic,
            candidateVoteRows.Count - candidateVotesPublic,
            sentimentLikes,
            sentimentDislikes,
            publicProposalVotes,
            publicCandidateVotes);
    }
}
