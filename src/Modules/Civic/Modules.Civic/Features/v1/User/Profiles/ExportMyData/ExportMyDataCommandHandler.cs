using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Profiles;
using FSH.Modules.Civic.Data;
using FSH.Modules.Identity.Contracts.Services;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Profiles.ExportMyData;

/// <summary>
/// Exports the caller's own data in the original minimal scope (ADR-0008):
/// Identity e-mail, Civic profile, own candidacies and votes cast. Own
/// proposals and chat history are deliberately excluded. Password step-up.
/// </summary>
public sealed class ExportMyDataCommandHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    ICivicProfileIntIdResolver profileResolver,
    IUserPasswordService passwordService,
    IUserProfileService identityProfileService)
    : ICommandHandler<ExportMyDataCommand, MyDataExportDto>
{
    public async ValueTask<MyDataExportDto> Handle(
        ExportMyDataCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        Guid userId = currentUser.GetUserId();
        if (userId == Guid.Empty || !currentUser.IsAuthenticated())
        {
            throw new UnauthorizedException("Eksport danych wymaga zalogowanego konta.");
        }

        var profile = await profileResolver
            .LoadProfileAsync(userId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException("Nie znaleziono profilu użytkownika.");

        await MyProfileLoader.VerifyPasswordAsync(passwordService, userId, command.Password, cancellationToken)
            .ConfigureAwait(false);

        string? email = null;
        try
        {
            var identityUser = await identityProfileService
                .GetAsync(userId.ToString(), cancellationToken)
                .ConfigureAwait(false);
            email = identityUser.Email;
        }
        catch (NotFoundException)
        {
            // The Identity account may already be gone (erasure in flight);
            // the Civic side of the export is still returned.
        }

        var candidates = await dbContext.Candidates
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(c => c.UserIntId == profile.Id)
            .OrderBy(c => c.CreatedAtUtc)
            .Select(c => new MyDataCandidateDto(c.Id, c.FullName, c.ElectionId, c.ElectoralDistrictId, c.IsActive, c.CreatedAtUtc))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var proposalVotes = await dbContext.ProposalVotes
            .AsNoTracking()
            .Where(v => v.UserIntId == profile.Id)
            .OrderBy(v => v.CreatedAtUtc)
            .Select(v => new { v.ProposalId, v.IsPublic, v.CreatedAtUtc })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var proposalTitles = await LoadTitlesAsync(proposalVotes.Select(v => v.ProposalId).Distinct(), cancellationToken)
            .ConfigureAwait(false);

        var candidateVotes = await dbContext.CandidateVotes
            .AsNoTracking()
            .Where(v => v.UserIntId == profile.Id)
            .OrderBy(v => v.CreatedAtUtc)
            .Select(v => new { v.ElectionId, v.CandidateId, v.IsPublic, v.CreatedAtUtc })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var candidateNames = await LoadCandidateNamesAsync(candidateVotes.Select(v => v.CandidateId).Distinct(), cancellationToken)
            .ConfigureAwait(false);

        return new MyDataExportDto(
            DateTime.UtcNow,
            userId,
            email,
            CivicProfileMapper.ToDto(profile, userId),
            candidates,
            proposalVotes.Select(v => new MyDataProposalVoteDto(
                v.ProposalId,
                proposalTitles.GetValueOrDefault(v.ProposalId),
                v.IsPublic,
                v.CreatedAtUtc)).ToList(),
            candidateVotes.Select(v => new MyDataCandidateVoteDto(
                v.ElectionId,
                v.CandidateId,
                candidateNames.GetValueOrDefault(v.CandidateId),
                v.IsPublic,
                v.CreatedAtUtc)).ToList());
    }

    private async Task<Dictionary<Guid, string>> LoadTitlesAsync(IEnumerable<Guid> proposalIds, CancellationToken cancellationToken)
    {
        var ids = proposalIds.ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        return await dbContext.Proposals
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(p => ids.Contains(p.Id))
            .Select(p => new { p.Id, p.Title })
            .ToDictionaryAsync(p => p.Id, p => p.Title, cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task<Dictionary<Guid, string>> LoadCandidateNamesAsync(IEnumerable<Guid> candidateIds, CancellationToken cancellationToken)
    {
        var ids = candidateIds.ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        return await dbContext.Candidates
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(c => ids.Contains(c.Id))
            .Select(c => new { c.Id, c.FullName })
            .ToDictionaryAsync(c => c.Id, c => c.FullName, cancellationToken)
            .ConfigureAwait(false);
    }
}
