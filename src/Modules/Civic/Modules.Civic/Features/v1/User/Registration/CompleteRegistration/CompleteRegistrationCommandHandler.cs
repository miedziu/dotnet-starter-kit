using System.Net;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Registration;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Profiles;
using FSH.Modules.Identity.Contracts.Services;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Registration.CompleteRegistration;

public sealed class CompleteRegistrationCommandHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    IUserProfileService profileService,
    ICivicProfileIntIdResolver profileResolver): ICommandHandler<CompleteRegistrationCommand, CivicProfileDto>
{
    public async ValueTask<CivicProfileDto> Handle(
        CompleteRegistrationCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        CivicUserProfile profile = await RegistrationGuard
            .LoadAsync(profileResolver, currentUser, command.RegistrationToken, cancellationToken)
            .ConfigureAwait(false);

        if (profile.DistrictCode is null || profile.CommuneCode is null)
        {
            throw new CustomException(
                "Choose a voivodeship, district and commune before finishing registration.",
                (IEnumerable<string>?)null,
                HttpStatusCode.BadRequest);
        }

        string handle = command.UserName.Trim();
        bool handleTaken = await dbContext.UserProfiles
            .AnyAsync(
                p => p.Id != profile.Id && p.UserName != null && EF.Functions.ILike(p.UserName, handle),
                cancellationToken)
            .ConfigureAwait(false);
        if (handleTaken)
        {
            throw new CustomException(
                $"The username '{handle}' is already taken.",
                (IEnumerable<string>?)null,
                HttpStatusCode.Conflict);
        }

        profile.CompleteRegistration(handle, command.FirstName, command.LastName);

        await profileService.UpdateAsync(
                currentUser.GetUserId().ToString(),
                profile.FirstName!,
                profile.LastName!,
                command.PhoneNumber?.Trim() ?? string.Empty,
                image: null!,
                deleteCurrentImage: false,
                locale: null,
                expectedConcurrencyStamps: null,
                cancellationToken)
            .ConfigureAwait(false);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return CivicProfileMapper.ToDto(profile, currentUser.GetUserId());
    }
}
