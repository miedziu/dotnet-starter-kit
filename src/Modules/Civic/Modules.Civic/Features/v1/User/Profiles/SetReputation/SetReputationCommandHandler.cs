using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Profiles;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Profiles;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Profiles.SetReputation;

/// <summary>
/// Admin-only absolute reputation set (e.g. -127 for a detected bot, 1 to
/// restore). Forward effects only: past approval snapshots are unchanged and
/// the target user is not notified.
/// </summary>
public sealed class SetReputationCommandHandler(
    CivicDbContext dbContext,
    ICivicProfileIntIdResolver profileResolver)
    : ICommandHandler<SetReputationCommand, CivicProfileDto>
{
    public async ValueTask<CivicProfileDto> Handle(
        SetReputationCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        CivicUserProfile profile = await profileResolver
            .LoadTrackedProfileAsync(command.UserId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Civic profile for user {command.UserId} was not found.");

        profile.SetReputation(command.Value);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        DateTime? lastProposalCreatedAtUtc = await dbContext.Proposals
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(p => p.AuthorUserIntId == profile.Id)
            .OrderByDescending(p => p.CreatedAtUtc)
            .Select(p => (DateTime?)p.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return CivicProfileMapper.ToDto(profile, command.UserId, lastProposalCreatedAtUtc);
    }
}
