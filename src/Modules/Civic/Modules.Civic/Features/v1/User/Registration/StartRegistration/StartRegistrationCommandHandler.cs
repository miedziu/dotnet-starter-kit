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
    IUserIntIdResolver identityIntIds,
    CivicDbContext dbContext,
    IMediator mediator)
    : ICommandHandler<StartRegistrationCommand, RegistrationStartedDto>
{
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(24);

    // Mirrors the portal capture cap: only the newest ten referrer user handles
    // submitted from /r/{username} visits are honoured.
    private const int MaxReferrerUsers = 10;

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

        int userIntId = await identityIntIds
            .GetIntIdAsync(userIdText, cancellationToken)
            .ConfigureAwait(false);

        // The Civic wizard signs the user in during step 1 (steps 2-3 are JWT +
        // registration-token authorised), but Identity's token generation rejects
        // accounts whose email is not confirmed yet - RegisterAsync only queues a
        // confirmation mail. Confirm the just-created account here, mirroring the
        // external-auth registration path which also creates confirmed users; the
        // wizard deliberately has no mailbox round-trip between its steps.
        await registrationService.AdminConfirmEmailAsync(userIdText, cancellationToken)
            .ConfigureAwait(false);

        List<int> referrerUserIntIds = await ResolveReferrerUserIdsAsync(
                command.ReferralUserNames,
                userIntId,
                cancellationToken)
            .ConfigureAwait(false);

        string token = CreateToken();
        CivicUserProfile profile = CivicUserProfile.StartRegistration(
            userIntId,
            token,
            DateTime.UtcNow.Add(TokenLifetime),
            requiredNameFilled: !string.IsNullOrWhiteSpace(command.RequiredName),
            termsVersion: command.TermsAccepted ? CivicUserProfile.CurrentDocumentVersion : null,
            privacyVersion: command.PrivacyAccepted ? CivicUserProfile.CurrentDocumentVersion : null,
            acceptedIpAddress: command.DocumentsIpAddress);

        // The profile row must exist before referral rows reference its PK
        // (FK). One transaction keeps profile + referrals atomic.
        await using var transaction = await dbContext.Database
            .BeginTransactionAsync(cancellationToken)
            .ConfigureAwait(false);

        dbContext.UserProfiles.Add(profile);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        foreach (int referrerUserIntId in referrerUserIntIds)
        {
            dbContext.Referrals.Add(CivicReferral.Create(referrerUserIntId, profile.Id));
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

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

    /// <summary>
    /// Resolves submitted referrer user handles to the internal IntIds of completed
    /// referrer user profiles. Matching is case-insensitive (username uniqueness is
    /// too), unknown or incomplete handles are silently dropped, and each
    /// referrer user is kept once in first-seen order. Only the newest
    /// <see cref="MaxReferrerUsers"/> handles are considered.
    /// </summary>
    private async Task<List<int>> ResolveReferrerUserIdsAsync(
        string[]? referralUserNames,
        int newUserIntId,
        CancellationToken cancellationToken)
    {
        var referrerUserIntIds = new List<int>();
        if (referralUserNames is null || referralUserNames.Length == 0)
        {
            return referrerUserIntIds;
        }

        string[] handles = referralUserNames.Length > MaxReferrerUsers
            ? referralUserNames[^MaxReferrerUsers..]
            : referralUserNames;

        var seen = new HashSet<int>();
        foreach (string? rawHandle in handles)
        {
            if (string.IsNullOrWhiteSpace(rawHandle))
            {
                continue;
            }

            string handle = rawHandle.Trim();

            // ILike is the module's case-insensitive match (as in step 3's
            // taken-username check); escape LIKE wildcards first, since '_'
            // is a legal username character and must match literally.
            string pattern = handle
                .Replace("\\", "\\\\", StringComparison.Ordinal)
                .Replace("%", "\\%", StringComparison.Ordinal)
                .Replace("_", "\\_", StringComparison.Ordinal);
            int? referrerUserIntId = await dbContext.UserProfiles
                .AsNoTracking()
                .Where(p => p.IsRegistrationComplete
                    && p.UserName != null
                    && EF.Functions.ILike(p.UserName, pattern))
                .Select(p => (int?)p.Id)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            if (referrerUserIntId is not null
                && referrerUserIntId.Value != newUserIntId
                && seen.Add(referrerUserIntId.Value))
            {
                referrerUserIntIds.Add(referrerUserIntId.Value);
            }
        }

        return referrerUserIntIds;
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
