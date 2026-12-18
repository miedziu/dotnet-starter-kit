using FSH.Framework.Core.Context;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Profiles;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Features.v1.Profiles;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Profiles.GetMyCivicProfile;

public sealed class GetMyCivicProfileQueryHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    ICivicProfileIntIdResolver profileResolver)
    : IQueryHandler<GetMyCivicProfileQuery, CivicProfileDto>
{
    public async ValueTask<CivicProfileDto> Handle(
        GetMyCivicProfileQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        Guid userId = currentUser.GetUserId();
        var profile = await profileResolver
            .LoadProfileAsync(userId, cancellationToken)
            .ConfigureAwait(false);

        if (profile is null)
        {
            return new CivicProfileDto(
                userId,
                UserName: null,
                DisplayName: null,
                FirstName: null,
                LastName: null,
                IsRegistrationComplete: false,
                VoivodeshipCode: null,
                DistrictCode: null,
                CommuneCode: null,
                CityCode: null,
                ElectoralDistrictId: null);
        }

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
