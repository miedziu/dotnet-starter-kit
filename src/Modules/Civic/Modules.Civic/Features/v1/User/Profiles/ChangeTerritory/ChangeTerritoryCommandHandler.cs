using System.Net;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Profiles;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Candidates;
using FSH.Modules.Civic.Features.v1.Proposals;
using FSH.Modules.Civic.Features.v1.Territories;
using Mediator;
using Microsoft.EntityFrameworkCore;
using FSH.Modules.Civic.Features.v1.Profiles;

namespace FSH.Modules.Civic.Features.v1.Profiles.ChangeTerritory;

/// <summary>
/// Self-service address change for Registered users. District-changing moves
/// are counted forever and increasingly delayed (see AddressChangeEvaluator);
/// while a wait is active every address change is blocked. On acceptance the
/// derived electoral district, the current-election Candidate district and
/// chat eligibility follow, and open ProposalVotes outside the new scope are
/// deleted — all in the shared context's single save.
/// </summary>
public sealed class ChangeTerritoryCommandHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    ICivicProfileIntIdResolver profileResolver): ICommandHandler<ChangeTerritoryCommand, CivicProfileDto>
{
    public async ValueTask<CivicProfileDto> Handle(
        ChangeTerritoryCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        Guid userId = currentUser.GetUserId();
        if (userId == Guid.Empty)
        {
            throw new UnauthorizedException("Zmiana terytorium wymaga zalogowanego konta.");
        }

        CivicUserProfile profile = await profileResolver
            .LoadTrackedProfileAsync(userId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException("Nie znaleziono profilu użytkownika.");

        if (!profile.IsRegistrationComplete)
        {
            throw new CustomException(
                "Dokończ rejestrację, aby kontynuować.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);
        }

        DateTime now = DateTime.UtcNow;

        TerritorySelection selection = await TerritoryValidator
            .ValidateAsync(
                dbContext,
                command.VoivodeshipCode,
                command.DistrictCode,
                command.CommuneCode,
                command.CityCode,
                cancellationToken)
            .ConfigureAwait(false);
        District district = selection.District;

        bool unchanged = profile.VoivodeshipCode == command.VoivodeshipCode
            && profile.DistrictCode == command.DistrictCode
            && profile.CommuneCode == selection.CommuneCode
            && profile.CityCode == selection.CityCode;
        if (unchanged)
        {
            return await ToDtoAsync(profile, userId, cancellationToken).ConfigureAwait(false);
        }

        if (AddressChangeEvaluator.BlockedUntil(profile, now) is { } blockedUntil)
        {
            throw new CustomException(
                $"Zmiana adresu jest zablokowana do {blockedUntil:O}.",
                (IEnumerable<string>?)null,
                HttpStatusCode.TooManyRequests);
        }

        bool districtChanging = profile.ElectoralDistrictId != district.ElectoralDistrictId;

        profile.SetTerritory(
            command.VoivodeshipCode,
            command.DistrictCode,
            selection.CommuneCode,
            selection.CityCode,
            district.ElectoralDistrictId);

        if (districtChanging)
        {
            profile.RegisterDistrictChange(now);
            await ReleaseOutOfDistrictCandidateVoteAsync(profile, cancellationToken).ConfigureAwait(false);
        }

        await DeleteOutOfScopeOpenVotesAsync(profile, now, cancellationToken).ConfigureAwait(false);
        await MoveCurrentCandidateAsync(profile, cancellationToken).ConfigureAwait(false);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return await ToDtoAsync(profile, userId, cancellationToken).ConfigureAwait(false);
    }

    private async Task DeleteOutOfScopeOpenVotesAsync(
        CivicUserProfile profile,
        DateTime now,
        CancellationToken cancellationToken)
    {
        List<ProposalVote> votes = await dbContext.ProposalVotes
            .Where(v => v.UserIntId == profile.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        if (votes.Count == 0)
        {
            return;
        }

        List<Guid> proposalIds = [.. votes.Select(v => v.ProposalId).Distinct()];
        Dictionary<Guid, Proposal> proposals = await dbContext.Proposals
            .AsNoTracking()
            .Where(p => proposalIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken)
            .ConfigureAwait(false);

        foreach (ProposalVote vote in votes)
        {
            if (proposals.TryGetValue(vote.ProposalId, out Proposal? proposal)
                && proposal.IsOpenAt(now)
                && !ProposalScope.Includes(
                    proposal.ScopeLevel,
                    proposal.ScopeId,
                    profile.VoivodeshipCode,
                    profile.DistrictCode,
                    profile.CommuneCode,
                    profile.CityCode))
            {
                dbContext.ProposalVotes.Remove(vote);
            }
        }
    }

    /// <summary>
    /// A district-changing move releases the current-election CandidateVote when
    /// its candidate stands outside the new ElectoralDistrict (points are
    /// district-restricted; ended-election rows stay for retrospection).
    /// </summary>
    private async Task ReleaseOutOfDistrictCandidateVoteAsync(
        CivicUserProfile profile,
        CancellationToken cancellationToken)
    {
        ElectionDefinition? currentElection = CivicElections.CurrentAt(DateTimeOffset.UtcNow);
        if (currentElection is null)
        {
            return;
        }

        CandidateVote? vote = await dbContext.CandidateVotes
            .FirstOrDefaultAsync(
                v => v.ElectionId == currentElection.Id && v.UserIntId == profile.Id,
                cancellationToken)
            .ConfigureAwait(false);
        if (vote is null)
        {
            return;
        }

        Guid? candidateDistrictId = await dbContext.Candidates
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(c => c.Id == vote.CandidateId)
            .Select(c => (Guid?)c.ElectoralDistrictId)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (candidateDistrictId is null || candidateDistrictId != profile.ElectoralDistrictId)
        {
            dbContext.CandidateVotes.Remove(vote);
        }
    }

    private async Task MoveCurrentCandidateAsync(
        CivicUserProfile profile,
        CancellationToken cancellationToken)
    {
        if (profile.ElectoralDistrictId is null)
        {
            return;
        }

        ElectionDefinition? currentElection = CivicElections.CurrentAt(DateTimeOffset.UtcNow);
        if (currentElection is null)
        {
            return;
        }

        Candidate? candidate = await dbContext.Candidates
            .FirstOrDefaultAsync(
                c => c.UserIntId == profile.Id && c.ElectionId == currentElection.Id,
                cancellationToken)
            .ConfigureAwait(false);

        if (candidate is not null && candidate.ElectoralDistrictId != profile.ElectoralDistrictId)
        {
            candidate.MoveElectoralDistrict(profile.ElectoralDistrictId.Value);
        }
    }

    private async Task<CivicProfileDto> ToDtoAsync(
        CivicUserProfile profile,
        Guid userId,
        CancellationToken cancellationToken)
    {
        DateTime? lastProposalCreatedAtUtc = await dbContext.Proposals
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(p => p.AuthorUserIntId == profile.Id)
            .OrderByDescending(p => p.CreatedAtUtc)
            .Select(p => (DateTime?)p.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return CivicProfileMapper.ToDto(profile, userId, lastProposalCreatedAtUtc);
    }
}
