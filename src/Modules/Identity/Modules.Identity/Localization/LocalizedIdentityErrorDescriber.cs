using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Localization;

namespace FSH.Modules.Identity.Localization;

/// <summary>
/// Localizes <see cref="IdentityError.Description"/> from the Identity catalog under the request
/// culture. The framework describer's English texts are culture-blind, so every service copying
/// <c>result.Errors[].Description</c> into a client response leaked English to Polish clients.
/// Codes stay identical to the framework's (callers compare by <c>Code</c>, never by text);
/// the neutral catalog entries reproduce the framework defaults verbatim as the ultimate fallback.
/// </summary>
public sealed class LocalizedIdentityErrorDescriber(IStringLocalizer<IdentityResources> localizer)
    : IdentityErrorDescriber
{
    public override IdentityError ConcurrencyFailure() =>
        new() { Code = nameof(ConcurrencyFailure), Description = localizer["Identity.Describer.ConcurrencyFailure"].Value };

    public override IdentityError DefaultError() =>
        new() { Code = nameof(DefaultError), Description = localizer["Identity.Describer.DefaultError"].Value };

    public override IdentityError DuplicateEmail(string? email) =>
        new() { Code = nameof(DuplicateEmail), Description = localizer["Identity.Describer.DuplicateEmail", email ?? string.Empty].Value };

    public override IdentityError DuplicateRoleName(string? role) =>
        new() { Code = nameof(DuplicateRoleName), Description = localizer["Identity.Describer.DuplicateRoleName", role ?? string.Empty].Value };

    public override IdentityError DuplicateUserName(string userName) =>
        new() { Code = nameof(DuplicateUserName), Description = localizer["Identity.Describer.DuplicateUserName", userName].Value };

    public override IdentityError InvalidEmail(string? email) =>
        new() { Code = nameof(InvalidEmail), Description = localizer["Identity.Describer.InvalidEmail", email ?? string.Empty].Value };

    public override IdentityError InvalidRoleName(string? role) =>
        new() { Code = nameof(InvalidRoleName), Description = localizer["Identity.Describer.InvalidRoleName", role ?? string.Empty].Value };

    public override IdentityError InvalidToken() =>
        new() { Code = nameof(InvalidToken), Description = localizer["Identity.Describer.InvalidToken"].Value };

    public override IdentityError InvalidUserName(string? userName) =>
        new() { Code = nameof(InvalidUserName), Description = localizer["Identity.Describer.InvalidUserName", userName ?? string.Empty].Value };

    public override IdentityError LoginAlreadyAssociated() =>
        new() { Code = nameof(LoginAlreadyAssociated), Description = localizer["Identity.Describer.LoginAlreadyAssociated"].Value };

    public override IdentityError PasswordMismatch() =>
        new() { Code = nameof(PasswordMismatch), Description = localizer["Identity.Describer.PasswordMismatch"].Value };

    public override IdentityError PasswordRequiresDigit() =>
        new() { Code = nameof(PasswordRequiresDigit), Description = localizer["Identity.Describer.PasswordRequiresDigit"].Value };

    public override IdentityError PasswordRequiresLower() =>
        new() { Code = nameof(PasswordRequiresLower), Description = localizer["Identity.Describer.PasswordRequiresLower"].Value };

    public override IdentityError PasswordRequiresNonAlphanumeric() =>
        new() { Code = nameof(PasswordRequiresNonAlphanumeric), Description = localizer["Identity.Describer.PasswordRequiresNonAlphanumeric"].Value };

    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) =>
        new() { Code = nameof(PasswordRequiresUniqueChars), Description = localizer["Identity.Describer.PasswordRequiresUniqueChars", uniqueChars].Value };

    public override IdentityError PasswordRequiresUpper() =>
        new() { Code = nameof(PasswordRequiresUpper), Description = localizer["Identity.Describer.PasswordRequiresUpper"].Value };

    public override IdentityError PasswordTooShort(int length) =>
        new() { Code = nameof(PasswordTooShort), Description = localizer["Identity.Describer.PasswordTooShort", length].Value };

    public override IdentityError RecoveryCodeRedemptionFailed() =>
        new() { Code = nameof(RecoveryCodeRedemptionFailed), Description = localizer["Identity.Describer.RecoveryCodeRedemptionFailed"].Value };

    public override IdentityError UserAlreadyHasPassword() =>
        new() { Code = nameof(UserAlreadyHasPassword), Description = localizer["Identity.Describer.UserAlreadyHasPassword"].Value };

    public override IdentityError UserAlreadyInRole(string role) =>
        new() { Code = nameof(UserAlreadyInRole), Description = localizer["Identity.Describer.UserAlreadyInRole", role].Value };

    public override IdentityError UserLockoutNotEnabled() =>
        new() { Code = nameof(UserLockoutNotEnabled), Description = localizer["Identity.Describer.UserLockoutNotEnabled"].Value };

    public override IdentityError UserNotInRole(string role) =>
        new() { Code = nameof(UserNotInRole), Description = localizer["Identity.Describer.UserNotInRole", role].Value };
}
