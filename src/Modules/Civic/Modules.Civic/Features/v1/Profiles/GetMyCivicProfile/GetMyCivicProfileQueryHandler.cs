using FSH.Framework.Core.Context;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Profiles;
using FSH.Modules.Civic.Data;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Profiles.GetMyCivicProfile;

public sealed class GetMyCivicProfileQueryHandler(CivicDbContext dbContext, ICurrentUser currentUser)
    : IQueryHandler<GetMyCivicProfileQuery, CivicProfileDto>
{
    public async ValueTask<CivicProfileDto> Handle(
        GetMyCivicProfileQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        Guid userId = currentUser.GetUserId();
        var profile = await dbContext.UserProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == userId, cancellationToken)
            .ConfigureAwait(false);

        return profile is null
            ? new CivicProfileDto(
                userId,
                UserName: null,
                DisplayName: null,
                FirstName: null,
                LastName: null,
                IsRegistrationComplete: false,
                VoivodeshipCode: null,
                DistrictCode: null,
                CommuneCode: null,
                ElectoralDistrictId: null,
                ReferralCode: null)
            : CivicProfileMapper.ToDto(profile);
    }
}
