using System.Net;
using System.Security.Cryptography;
using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Registration;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Identity.Contracts.Services;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Registration.StartExternalRegistration;

/// <summary>
/// Starts the Civic profile for an already signed-in external-auth user.
/// The Identity account exists (created/linked by the external callback);
/// this only opens the profile with a registration token for steps 2-3.
/// Resuming an incomplete registration returns its existing token.
/// </summary>
public sealed class StartExternalRegistrationCommandHandler(
    CivicDbContext dbContext,
    ICurrentUser currentUser,
    IUserIntIdResolver identityIntIds)
    : ICommandHandler<StartExternalRegistrationCommand, ExternalRegistrationStartedDto>
{
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(24);

    public async ValueTask<ExternalRegistrationStartedDto> Handle(
        StartExternalRegistrationCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        Guid userId = currentUser.GetUserId();
        if (userId == Guid.Empty)
        {
            throw new CustomException(
                "Rejestracja zewnętrzna wymaga zalogowanego konta.",
                (IEnumerable<string>?)null,
                HttpStatusCode.Unauthorized);
        }

        int userIntId = await identityIntIds
            .GetIntIdAsync(userId.ToString(), cancellationToken)
            .ConfigureAwait(false);

        CivicUserProfile? existing = await dbContext.UserProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == userIntId, cancellationToken)
            .ConfigureAwait(false);

        if (existing is not null)
        {
            if (existing.IsRegistrationComplete)
            {
                throw new CustomException(
                    "Rejestracja jest już ukończona.",
                    (IEnumerable<string>?)null,
                    HttpStatusCode.Conflict);
            }

            if (!string.IsNullOrWhiteSpace(existing.RegistrationToken))
            {
                return new ExternalRegistrationStartedDto(existing.RegistrationToken);
            }

            // Incomplete profile without a live token (expired): fall through
            // is impossible (PK exists), so re-issue by replacing the row state
            // is not supported — the token from step 1 of the password flow is
            // only absent here for externally created accounts. Treat as conflict.
            throw new CustomException(
                "Rejestracja wymaga ponownego rozpoczęcia.",
                (IEnumerable<string>?)null,
                HttpStatusCode.Conflict);
        }

        string token = CreateToken();
        CivicUserProfile profile = CivicUserProfile.StartRegistration(
            userIntId,
            token,
            DateTime.UtcNow.Add(TokenLifetime),
            requiredNameFilled: false,
            termsVersion: command.TermsAccepted ? CivicUserProfile.CurrentDocumentVersion : null,
            privacyVersion: command.PrivacyAccepted ? CivicUserProfile.CurrentDocumentVersion : null);

        dbContext.UserProfiles.Add(profile);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return new ExternalRegistrationStartedDto(token);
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
