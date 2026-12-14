using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Profiles;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Profiles;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Profiles.SetVoteVisibilityDefaults;

/// <summary>Updates the caller's per-type vote-visibility defaults (future votes only).</summary>
public sealed class SetVoteVisibilityDefaultsCommandHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    ICivicProfileIntIdResolver profileResolver)
    : ICommandHandler<SetVoteVisibilityDefaultsCommand, CivicProfileDto>
{
    public async ValueTask<CivicProfileDto> Handle(
        SetVoteVisibilityDefaultsCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        Guid userId = currentUser.GetUserId();
        if (userId == Guid.Empty)
        {
            throw new UnauthorizedException("Ustawienia prywatności głosów wymagają zalogowanego konta.");
        }

        CivicUserProfile profile = await profileResolver
            .LoadTrackedProfileAsync(userId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException("Nie znaleziono profilu użytkownika.");

        profile.SetVoteVisibilityDefaults(
            command.ProposalVotesPublicByDefault,
            command.CandidateVotesPublicByDefault);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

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
