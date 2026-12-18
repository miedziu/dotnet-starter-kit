using FSH.Modules.Civic.Contracts.Dtos;
using Mediator;

namespace FSH.Modules.Civic.Contracts.v1.Registration;

/// <summary>
/// Step 1 of registration, anonymous: creates the Identity account and starts a
/// Civic profile with an opaque registration token. The account is signed in
/// immediately so steps 2 and 3 can be authorised by JWT + token.
/// </summary>
/// <param name="Email">Account email.</param>
/// <param name="Password">Password.</param>
/// <param name="ConfirmPassword">Must match <paramref name="Password"/>.</param>
/// <param name="PhoneNumber">Optional phone number.</param>
/// <param name="ReferralUserNames">
/// Referrer users' display handles captured from <c>/r/{username}</c> visits, newest last.
/// Up to ten are honoured; unknown or incomplete handles are silently ignored.
/// </param>
/// <param name="Origin">Request origin, used to build the email-confirmation link.</param>
/// <param name="RequiredName">Hidden form field real users leave empty; filling it marks a bot-like registration (reputation -128).</param>
/// <param name="TermsAndPrivacyAccepted">Must be true: acceptance of the current terms and privacy-policy versions is recorded (ADR-0008).</param>
public sealed record StartRegistrationCommand(
    string Email,
    string Password,
    string ConfirmPassword,
    string? PhoneNumber,
    string[]? ReferralUserNames,
    string Origin,
    string? RequiredName = null,
    bool TermsAndPrivacyAccepted = false) : ICommand<RegistrationStartedDto>;

/// <summary>
/// External-auth variant of step 1: the caller is already signed in through an
/// external provider (Google/Facebook/GovPl), so no Identity account or
/// password is created — only the Civic profile is started. Idempotent for an
/// incomplete profile (returns the existing registration token).
/// </summary>
/// <param name="TermsAndPrivacyAccepted">Must be true: acceptance of the current terms and privacy-policy versions is recorded (ADR-0008).</param>
public sealed record StartExternalRegistrationCommand(
    bool TermsAndPrivacyAccepted = false) : ICommand<ExternalRegistrationStartedDto>;

/// <summary>
/// Step 2: stores the chosen territory and resolves the electoral district.
/// The powiat is required; the commune and city are optional. A commune with
/// exactly one city gets that city filled in by the handler.
/// </summary>
public sealed record SetRegistrationTerritoryCommand(
    string RegistrationToken,
    int VoivodeshipCode,
    int DistrictCode,
    int? CommuneCode = null,
    int? CityCode = null) : ICommand<CivicProfileDto>;

/// <summary>Step 3: stores the display username and names, and records the referral.</summary>
public sealed record CompleteRegistrationCommand(
    string RegistrationToken,
    string UserName,
    string FirstName,
    string LastName,
    string? PhoneNumber) : ICommand<CivicProfileDto>;
