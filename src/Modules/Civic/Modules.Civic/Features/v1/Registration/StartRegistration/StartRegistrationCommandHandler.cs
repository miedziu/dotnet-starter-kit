using System.Security.Cryptography;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Registration;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Identity.Contracts.DTOs;
using FSH.Modules.Identity.Contracts.Services;
using FSH.Modules.Identity.Contracts.v1.Tokens.TokenGeneration;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Registration.StartRegistration;

public sealed class StartRegistrationCommandHandler(
    IUserRegistrationService registrationService,
    CivicDbContext dbContext,
    IMediator mediator)
    : ICommandHandler<StartRegistrationCommand, RegistrationStartedDto>
{
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(24);

    public async ValueTask<RegistrationStartedDto> Handle(
        StartRegistrationCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string email = command.Email.Trim();
        string identityUserName = $"u{Guid.NewGuid():N}";

        string userIdText = await registrationService.RegisterAsync(
                firstName: string.Empty,
                lastName: string.Empty,
                email: email,
                userName: identityUserName,
                password: command.Password,
                confirmPassword: command.ConfirmPassword,
                phoneNumber: command.PhoneNumber?.Trim() ?? string.Empty,
                origin: command.Origin,
                cancellationToken)
            .ConfigureAwait(false);

        if (!Guid.TryParse(userIdText, out Guid userId))
        {
            throw new CustomException("Registration returned an unrecognised user id.");
        }

        // The Civic wizard signs the user in during step 1 (steps 2-3 are JWT +
        // registration-token authorised), but Identity's token generation rejects
        // accounts whose email is not confirmed yet - RegisterAsync only queues a
        // confirmation mail. Confirm the just-created account here, mirroring the
        // external-auth registration path which also creates confirmed users; the
        // wizard deliberately has no mailbox round-trip between its steps.
        await registrationService.AdminConfirmEmailAsync(userIdText, cancellationToken)
            .ConfigureAwait(false);

        Guid? referrerId = null;
        if (!string.IsNullOrWhiteSpace(command.ReferralUserName))
        {
            string handle = command.ReferralUserName.Trim();
            referrerId = await dbContext.UserProfiles
                .AsNoTracking()
                .Where(p => p.UserName == handle && p.IsRegistrationComplete)
                .Select(p => (Guid?)p.Id)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);
        }

        string token = CreateToken();
        CivicUserProfile profile = CivicUserProfile.StartRegistration(
            userId,
            token,
            DateTime.UtcNow.Add(TokenLifetime),
            referrerId);

        dbContext.UserProfiles.Add(profile);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        TokenResponse tokens = await mediator
            .Send(new GenerateTokenCommand(email, command.Password), cancellationToken)
            .ConfigureAwait(false);

        return new RegistrationStartedDto(
            userId,
            token,
            tokens.AccessToken,
            tokens.RefreshToken,
            tokens.AccessTokenExpiresAt,
            tokens.RefreshTokenExpiresAt);
    }

    private static string CreateToken()
    {
        byte[] bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }
}
