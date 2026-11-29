using FSH.Framework.Core.Common;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Eventing.Outbox;
using FSH.Framework.Jobs.Services;
using FSH.Framework.Mailing;
using FSH.Framework.Mailing.Services;
using FSH.Framework.Shared.Constants;
using FSH.Modules.Identity.Contracts.DTOs;
using FSH.Modules.Identity.Contracts.Events;
using FSH.Modules.Identity.Contracts.Services;
using FSH.Modules.Identity.Data;
using FSH.Modules.Identity.Domain;
using FSH.Modules.Identity.Localization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Net;
using System.Security.Claims;
using System.Text;

namespace FSH.Modules.Identity.Services;

internal sealed class UserRegistrationService(
    UserManager<FshUser> userManager,
    IdentityDbContext db,
    IJobService jobService,
    IMailService mailService,
    IOutboxStore outboxStore,
    IStringLocalizer<IdentityResources> localizer) : IUserRegistrationService
{
    public async Task<string> RegisterStep1Async(
        string email,
        string password,
        string confirmPassword,
        string origin,
        string[]? referralUsernames = null,
        CancellationToken ct = default)
    {
        ValidatePasswordMatch(password, confirmPassword);

        // Check if email already exists
        if (await userManager.FindByEmailAsync(email) is not null)
        {
            throw new CustomException(
                "An error occurred while registering the user.",
                ["Email is already in use."],
                HttpStatusCode.BadRequest);
        }

        // Use explicit transaction to ensure all operations are atomic
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        FshUser? user = null;
        try
        {
            // Create user with UserManager - this saves the user immediately
            user = await CreateUserWithPasswordAsync(email, password);

            // Assign role and groups within transaction
            await AssignDefaultRoleAndGroupsAsync(user, "System", ct);

            // Process referral usernames
            if (referralUsernames?.Length > 0)
            {
                await ProcessReferralsAsync(user.Id, referralUsernames, ct);
            }

            // Send confirmation email (background job - not part of transaction)
            await SendConfirmationEmailAsync(user, origin, ct);

            // Record registration and add outbox message
            await PublishUserRegisteredAsync(user, "Identity", ct);

            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return user.Id;
        }
        catch
        {
            // Rollback transaction
            await transaction.RollbackAsync(ct);

            // Compensation: delete the user if it was created
            if (user is not null)
            {
                var deleteResult = await userManager.DeleteAsync(user);
                if (!deleteResult.Succeeded)
                {
                    // Log the cleanup failure but don't throw - the original exception is more important
                    // In production, you'd want to log this to an error tracking system
                }
            }

            throw;
        }
    }

    public async Task<bool> UpdateUserAddressAsync(
        string userId,
        short? districtId,
        short? communeId,
        CancellationToken ct = default)
    {
        var user = await userManager.Users
            .FirstOrDefaultAsync(u => u.Id == userId, ct);

        if (user is null)
        {
            throw new NotFoundException($"User {userId} was not found.");
        }

        user.DistrictId = districtId;
        user.CommuneId = communeId;

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description).ToList();
            throw new CustomException(
                "Failed to update user address.",
                errors,
                HttpStatusCode.BadRequest);
        }

        // Return true if profile is complete (has all required fields)
        return !string.IsNullOrEmpty(user.FirstName) &&
               !string.IsNullOrEmpty(user.LastName) &&
               !string.IsNullOrEmpty(user.UserName);
    }

    public async Task<UserDto> UpdateUserProfileAsync(
        string userId,
        string firstName,
        string lastName,
        string userName,
        CancellationToken ct = default)
    {
        var user = await userManager.Users
            .FirstOrDefaultAsync(u => u.Id == userId, ct);

        if (user is null)
        {
            throw new NotFoundException($"User {userId} was not found.");
        }

        user.FirstName = firstName;
        user.LastName = lastName;
        user.UserName = userName;

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description).ToList();
            throw new CustomException(
                "Failed to update user profile.",
                errors,
                HttpStatusCode.BadRequest);
        }

        return new UserDto
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            UserName = user.UserName,
            Email = user.Email,
            IsActive = user.IsActive,
            EmailConfirmed = user.EmailConfirmed,
            PhoneNumber = user.PhoneNumber,
            ImageUrl = user.ImageUrl?.ToString(),
            TwoFactorEnabled = user.TwoFactorEnabled,
            DistrictId = user.DistrictId,
            CommuneId = user.CommuneId
        };
    }

    public async Task<string> GetOrCreateFromPrincipalAsync(ClaimsPrincipal principal, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(principal);

        var email = ExtractEmailFromPrincipal(principal);

        var existingUser = await userManager.FindByEmailAsync(email);
        if (existingUser is not null)
        {
            return existingUser.Id;
        }

        var user = await CreateUserFromPrincipalAsync(principal, email);
        await AssignDefaultRoleAndGroupsAsync(user, "ExternalAuth", ct);
        await PublishUserRegisteredAsync(user, "Identity.ExternalAuth", ct);

        return user.Id;
    }

    public async Task<string> RegisterAsync(
        string firstName,
        string lastName,
        string email,
        string userName,
        string password,
        string confirmPassword,
        string phoneNumber,
        string origin,
        string[]? referralUsernames = null,
        CancellationToken ct = default)
    {
        ValidatePasswordMatch(password, confirmPassword);

        // Use explicit transaction to ensure all operations are atomic
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        FshUser? user = null;
        try
        {
            // Create user with UserManager - this saves the user immediately
            user = await CreateUserWithPasswordAsync(firstName, lastName, email, userName, password, phoneNumber);

            // Assign role and groups within transaction
            await AssignDefaultRoleAndGroupsAsync(user, "System", ct);

            // Process referral usernames
            if (referralUsernames?.Length > 0)
            {
                await ProcessReferralsAsync(user.Id, referralUsernames, ct);
            }

            await SendConfirmationEmailAsync(user, origin, ct);
            await PublishUserRegisteredAsync(user, "Identity", ct);

            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return user.Id;
        }
        catch
        {
            // Rollback transaction
            await transaction.RollbackAsync(ct);

            // Compensation: delete the user if it was created
            if (user is not null)
            {
                var deleteResult = await userManager.DeleteAsync(user);
                if (!deleteResult.Succeeded)
                {
                    // Log the cleanup failure but don't throw - the original exception is more important
                    // In production, you'd want to log this to an error tracking system
                }
            }

            throw;
        }
    }

    private async Task ProcessReferralsAsync(string newReferredUserId, string[] referralUsernames, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(newReferredUserId);
        ArgumentNullException.ThrowIfNull(referralUsernames);

        // Limit to 10 referral usernames, keeping the most recent (last) entries
        if (referralUsernames.Length > 10)
        {
            referralUsernames = referralUsernames[^(referralUsernames.Length - 10)..];
        }

        // Normalize and filter valid usernames
        var normalizedUsernames = referralUsernames
            .Where(u => !string.IsNullOrWhiteSpace(u))
            .Select(u => u.ToUpperInvariant())
            .ToList();

        if (normalizedUsernames.Count == 0) return;

        // Get the IntId for the referred user
        var newReferredUserIntId = await db.Users
            .AsNoTracking()
            .Where(u => u.Id == newReferredUserId)
            .Select(u => u.IntId)
            .FirstOrDefaultAsync(ct);

        if (newReferredUserIntId == 0) throw new CustomException("Unexpected error occurred."); // should not happen, remove?

        // Find existing referrals to exclude
        var existing = await db.Referrals
            .Where(r => r.NewReferredUserId == newReferredUserIntId)
            .Select(r => r.ReferrerUserId)
            .ToHashSetAsync(ct);

        // Find valid referrers by normalized usernames and get their IntIds
        var validReferrerIntIds = await db.Users
            .AsNoTracking()
            .Where(u => u.NormalizedUserName != null && normalizedUsernames.Contains(u.NormalizedUserName))
            .Select(u => u.IntId)
            .ToHashSetAsync(ct);

        // Create new referrals
        var newReferrals = validReferrerIntIds
            .Except(existing)
            .Select(id => Domain.Referral.Create(id, newReferredUserIntId))
            .ToList();

        if (newReferrals.Count > 0)
        {
            db.Referrals.AddRange(newReferrals);
        }
    }

    public async Task<string> ConfirmEmailAsync(string userId, string code, CancellationToken ct)
    {
        var user = await userManager.Users
            .Where(u => u.Id == userId && !u.EmailConfirmed)
            .FirstOrDefaultAsync(ct);

        _ = user ?? throw new CustomException("An error occurred while confirming E-Mail.")
            .Localized<IdentityResources>("Identity.EmailConfirmationError");

        code = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
        var result = await userManager.ConfirmEmailAsync(user, code);

        return result.Succeeded
            // The success text is what the confirm-email page shows the user, so it localizes like the
            // failure below; the old developer hint about /api/tokens is gone from the user's screen.
            ? localizer["Identity.EmailConfirmed", user.Email!].Value
            : throw new CustomException(string.Format(CultureInfo.InvariantCulture, "An error occurred while confirming {0}", user.Email))
                .Localized<IdentityResources>("Identity.EmailConfirmationFailedFor", user.Email!);
    }

    public async Task AdminConfirmEmailAsync(string userId, CancellationToken ct = default)
    {
        var user = await userManager.Users
            .Where(u => u.Id == userId)
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException($"User {userId} was not found.")
                .Localized<IdentityResources>("Identity.UserNotFoundById", userId);

        // Idempotent: a second confirm is a no-op rather than an error.
        if (user.EmailConfirmed)
        {
            return;
        }

        user.EmailConfirmed = true;
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            throw new CustomException(string.Format(
                CultureInfo.InvariantCulture,
                "An error occurred while confirming the email for {0}: {1}",
                user.Email,
                string.Join("; ", result.Errors.Select(e => e.Description))))
                .Localized<IdentityResources>("Identity.EmailConfirmationFailedWithErrors", user.Email!, string.Join("; ", result.Errors.Select(e => e.Description)));
        }
    }

    public async Task ResendConfirmationEmailAsync(string userId, string origin, CancellationToken ct = default)
    {
        var user = await userManager.Users
            .Where(u => u.Id == userId)
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException($"User {userId} was not found.")
                .Localized<IdentityResources>("Identity.UserNotFoundById", userId);

        if (user.EmailConfirmed)
        {
            throw new CustomException(string.Format(
                CultureInfo.InvariantCulture,
                "The email for {0} is already confirmed.",
                user.Email))
                .Localized<IdentityResources>("Identity.EmailAlreadyConfirmed", user.Email!);
        }

        await SendConfirmationEmailAsync(user, origin, ct);
    }

    public async Task<string> ConfirmPhoneNumberAsync(string userId, string code, CancellationToken ct = default)
    {
        var user = await userManager.Users
            .Where(u => u.Id == userId && !u.PhoneNumberConfirmed)
            .FirstOrDefaultAsync(ct);

        _ = user ?? throw new CustomException("An error occurred while confirming phone number.")
            .Localized<IdentityResources>("Identity.PhoneConfirmationError");

        code = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
        var result = await userManager.ChangePhoneNumberAsync(user, user.PhoneNumber!, code);

        return result.Succeeded
            ? string.Format(CultureInfo.InvariantCulture, "Phone number {0} confirmed successfully.", user.PhoneNumber)
            : throw new CustomException(string.Format(CultureInfo.InvariantCulture, "An error occurred while confirming phone number {0}", user.PhoneNumber))
                .Localized<IdentityResources>("Identity.PhoneConfirmationFailedFor", user.PhoneNumber!);
    }

    private static string ExtractEmailFromPrincipal(ClaimsPrincipal principal)
    {
        return principal.FindFirstValue(ClaimTypes.Email)
            ?? principal.FindFirstValue("email")
            ?? throw new CustomException("Email claim is required for external authentication.")
                .Localized<IdentityResources>("Identity.EmailClaimRequired");
    }

    private async Task<FshUser> CreateUserFromPrincipalAsync(ClaimsPrincipal principal, string email)
    {
        var (firstName, lastName, userName) = ExtractUserInfoFromPrincipal(principal, email);

        userName = await EnsureUniqueUserNameAsync(userName);

        var user = new FshUser
        {
            Email = email,
            UserName = userName,
            FirstName = firstName,
            LastName = lastName,
            CreatedAt = TimeProvider.System.GetUtcNow().UtcDateTime,
            EmailConfirmed = true,
            PhoneNumberConfirmed = false,
            IsActive = true
        };

        var result = await userManager.CreateAsync(user);
        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description).ToList();
            throw new CustomException(
                "Failed to create user from external principal.",
                errors,
                HttpStatusCode.BadRequest)
                .Localized<IdentityResources>("Identity.FailedToCreateUserFromPrincipal");
        }

        return user;
    }

    private static (string firstName, string lastName, string userName) ExtractUserInfoFromPrincipal(
        ClaimsPrincipal principal, string email)
    {
        var firstName = principal.FindFirstValue(ClaimTypes.GivenName)
            ?? principal.FindFirstValue("given_name")
            ?? string.Empty;

        var lastName = principal.FindFirstValue(ClaimTypes.Surname)
            ?? principal.FindFirstValue("family_name")
            ?? string.Empty;

        var userName = principal.FindFirstValue(ClaimTypes.Name)
            ?? principal.FindFirstValue("preferred_username")
            ?? email.Split('@')[0];

        return (firstName, lastName, userName);
    }

    private async Task<string> EnsureUniqueUserNameAsync(string userName)
    {
        if (await userManager.FindByNameAsync(userName) is not null)
        {
            // Cap the base, not the whole string: the result is still at most 20 characters, but at
            // least 8 random hex characters survive however long the colliding name is.
            return $"{userName[..Math.Min(userName.Length, 11)]}_{Guid.NewGuid():N}"[..20];
        }
        return userName;
    }

    private static void ValidatePasswordMatch(string password, string confirmPassword)
    {
        if (password != confirmPassword)
        {
            throw new CustomException(
                "Passwords do not match.",
                errors: null,
                HttpStatusCode.BadRequest)
                .Localized<IdentityResources>("Identity.PasswordsDoNotMatch");
        }
    }

    private async Task<FshUser> CreateUserWithPasswordAsync(
        string firstName,
        string lastName,
        string email,
        string userName,
        string password,
        string phoneNumber)
    {
        var user = new FshUser
        {
            Email = email,
            FirstName = firstName,
            LastName = lastName,
            UserName = userName,
            PhoneNumber = phoneNumber,
            CreatedAt = TimeProvider.System.GetUtcNow().UtcDateTime,
            IsActive = true,
            EmailConfirmed = false,
            PhoneNumberConfirmed = false,
        };

        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            // Identity create failures (duplicate email/username, password policy, …) are
            // client-input errors, not server faults — surface them as 400 with the specific
            // reasons so the caller sees *why* registration failed, not a bare 500.
            var errors = result.Errors.Select(error => error.Description).ToList();
            throw new CustomException(
                "Unable to register the user.",
                errors,
                HttpStatusCode.BadRequest)
                .Localized<IdentityResources>("Identity.UnableToRegisterUser");
        }

        return user;
    }

    private async Task<FshUser> CreateUserWithPasswordAsync(
        string email,
        string password)
    {
        var user = new FshUser
        {
            Email = email,
            CreatedAt = TimeProvider.System.GetUtcNow().UtcDateTime,
            IsActive = true,
            EmailConfirmed = false,
            PhoneNumberConfirmed = false,
        };

        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(error => error.Description).ToList();
            throw new CustomException(
                "Unable to register the user.",
                errors,
                HttpStatusCode.BadRequest);
        }

        return user;
    }

    private async Task AssignDefaultRoleAndGroupsAsync(
        FshUser user,
        string source,
        CancellationToken ct = default)
    {
        var roleResult = await userManager.AddToRoleAsync(user, RoleConstants.Basic);
        if (!roleResult.Succeeded)
        {
            var errors = roleResult.Errors.Select(e => e.Description).ToList();
            throw new CustomException(
                "Failed to assign default role to user.",
                errors,
                HttpStatusCode.BadRequest);
        }

        var defaultGroups = await db.Groups
            .AsNoTracking()
            .Where(g => g.IsDefault && g.DeletedAt == null)
            .ToListAsync(ct);

        foreach (var group in defaultGroups)
        {
            db.UserGroups.Add(UserGroup.Create(user.IntId, group.Id, source));
        }
    }

    private async Task SendConfirmationEmailAsync(FshUser user, string origin, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(user.Email))
        {
            return;
        }

        string emailVerificationUri = await GetEmailVerificationUriAsync(user, origin);
        string emailBody = BuildConfirmationEmailHtml(user.FirstName ?? user.UserName ?? "User", emailVerificationUri);

        var mailRequest = new MailRequest(
            new Collection<string> { user.Email },
            "Confirm Your Email Address",
            emailBody,
            textBody: $"Please confirm your email address using the following link: {emailVerificationUri}");

        jobService.Enqueue("email", () => mailService.SendAsync(mailRequest, ct));
    }

    private async Task PublishUserRegisteredAsync(FshUser user, string source, CancellationToken ct = default)
    {
        user.RecordRegistered();

        var integrationEvent = new UserRegisteredIntegrationEvent(
            Id: Guid.NewGuid(),
            OccurredAt: TimeProvider.System.GetUtcNow().UtcDateTime,
            CorrelationId: Guid.NewGuid().ToString(),
            Source: source,
            UserId: user.Id,
            Email: user.Email ?? string.Empty,
            FirstName: user.FirstName ?? string.Empty,
            LastName: user.LastName ?? string.Empty);

        // Use AddToContextAsync to defer saving until the transaction commits
        await outboxStore.AddToContextAsync(integrationEvent, ct).ConfigureAwait(false);
    }

    private async Task<string> GetEmailVerificationUriAsync(FshUser user, string origin)
    {
        string code = await userManager.GenerateEmailConfirmationTokenAsync(user);
        code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));

        // Point at the SPA confirm-email page on the front-end the user registered from, which in turn
        // calls the API. The origin argument is the already-resolved front-end origin.
        const string route = "confirm-email";
        var endpointUri = new Uri(string.Concat($"{origin.TrimEnd('/')}/", route));

        string verificationUri = QueryHelpers.AddQueryString(endpointUri.ToString(), QueryStringKeys.UserId, user.Id);
        verificationUri = QueryHelpers.AddQueryString(verificationUri, QueryStringKeys.Code, code);

        return verificationUri;
    }

    private static string BuildConfirmationEmailHtml(string userName, string confirmationUrl)
    {
        return $"""
            <!DOCTYPE html>
            <html>
            <head>
                <meta charset="utf-8">
                <meta name="viewport" content="width=device-width, initial-scale=1.0">
                <title>Confirm Your Email</title>
            </head>
            <body style="margin: 0; padding: 0; font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, 'Helvetica Neue', Arial, sans-serif; background-color: #f8fafc;">
                <table role="presentation" style="width: 100%; border-collapse: collapse;">
                    <tr>
                        <td align="center" style="padding: 40px 0;">
                            <table role="presentation" style="width: 100%; max-width: 600px; border-collapse: collapse; background-color: #ffffff; border-radius: 8px; box-shadow: 0 4px 6px rgba(0, 0, 0, 0.1);">
                                <tr>
                                    <td style="padding: 40px 40px 30px 40px; text-align: center; background-color: #2563eb; border-radius: 8px 8px 0 0;">
                                        <h1 style="margin: 0; color: #ffffff; font-size: 24px; font-weight: 600;">Confirm Your Email Address</h1>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="padding: 40px;">
                                        <p style="margin: 0 0 20px 0; color: #334155; font-size: 16px; line-height: 1.6;">
                                            Hi {System.Net.WebUtility.HtmlEncode(userName)},
                                        </p>
                                        <p style="margin: 0 0 20px 0; color: #334155; font-size: 16px; line-height: 1.6;">
                                            Thank you for registering! Please confirm your email address by clicking the button below:
                                        </p>
                                        <table role="presentation" style="width: 100%; border-collapse: collapse;">
                                            <tr>
                                                <td align="center" style="padding: 30px 0;">
                                                    <a href="{System.Net.WebUtility.HtmlEncode(confirmationUrl)}" style="display: inline-block; padding: 14px 32px; background-color: #2563eb; color: #ffffff; text-decoration: none; font-size: 16px; font-weight: 600; border-radius: 6px;">
                                                        Confirm Email Address
                                                    </a>
                                                </td>
                                            </tr>
                                        </table>
                                        <p style="margin: 0 0 20px 0; color: #64748b; font-size: 14px; line-height: 1.6;">
                                            If the button doesn't work, copy and paste this link into your browser:
                                        </p>
                                        <p style="margin: 0 0 20px 0; color: #2563eb; font-size: 14px; line-height: 1.6; word-break: break-all;">
                                            {System.Net.WebUtility.HtmlEncode(confirmationUrl)}
                                        </p>
                                        <p style="margin: 30px 0 0 0; color: #64748b; font-size: 14px; line-height: 1.6;">
                                            If you didn't create an account, you can safely ignore this email.
                                        </p>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="padding: 20px 40px; background-color: #f1f5f9; border-radius: 0 0 8px 8px; text-align: center;">
                                        <p style="margin: 0; color: #94a3b8; font-size: 12px;">
                                            This is an automated message. Please do not reply to this email.
                                        </p>
                                    </td>
                                </tr>
                            </table>
                        </td>
                    </tr>
                </table>
            </body>
            </html>
            """;
    }
}