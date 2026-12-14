using System.Globalization;
using FSH.Modules.Identity.Localization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace Identity.Tests.Localization;

// The describer is the single place IdentityError descriptions localize: services copy
// result.Errors[].Description verbatim into client responses, so a culture-blind describer
// would leak the framework's English under a Polish request. Codes must stay identical to the
// framework's — callers compare by Code (UserProfileService concurrency check), never by text.
public sealed class LocalizedIdentityErrorDescriberTests
{
    private static LocalizedIdentityErrorDescriber BuildDescriber()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddLocalization(o => o.ResourcesPath = "");
        var localizer = services.BuildServiceProvider()
            .GetRequiredService<IStringLocalizer<IdentityResources>>();
        return new LocalizedIdentityErrorDescriber(localizer);
    }

    private static T UnderCulture<T>(string culture, Func<T> action)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo(culture);
            return action();
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void Password_policy_errors_localize_with_code_unchanged()
    {
        var describer = BuildDescriber();

        var en = UnderCulture("en-US", () => describer.PasswordRequiresLower());
        en.Code.ShouldBe("PasswordRequiresLower");
        en.Description.ShouldBe("Passwords must have at least one lowercase ('a'-'z').");

        var pl = UnderCulture("pl-PL", () => describer.PasswordRequiresLower());
        pl.Code.ShouldBe("PasswordRequiresLower");
        pl.Description.ShouldBe("Hasło musi zawierać co najmniej jedną małą literę ('a'-'z').");
        pl.Description.ShouldNotBe(en.Description);
    }

    [Fact]
    public void Argument_carrying_errors_format_the_argument_in_both_cultures()
    {
        var describer = BuildDescriber();

        var enShort = UnderCulture("en-US", () => describer.PasswordTooShort(8));
        enShort.Code.ShouldBe("PasswordTooShort");
        enShort.Description.ShouldBe("Passwords must be at least 8 characters.");

        var plShort = UnderCulture("pl-PL", () => describer.PasswordTooShort(8));
        plShort.Code.ShouldBe("PasswordTooShort");
        plShort.Description.ShouldBe("Hasło musi mieć co najmniej 8 znaków.");

        var plDuplicate = UnderCulture("pl-PL", () => describer.DuplicateEmail("a@b.pl"));
        plDuplicate.Code.ShouldBe("DuplicateEmail");
        plDuplicate.Description.ShouldBe("Adres e-mail 'a@b.pl' jest już zajęty.");
    }

    // New describer keys exist only in the neutral (en) and pl-PL catalogs by design;
    // a pt-BR request falls back to the neutral English text rather than leaking the raw key.
    [Fact]
    public void Keys_without_a_ptBR_translation_fall_back_to_the_neutral_catalog()
    {
        var describer = BuildDescriber();

        var pt = UnderCulture("pt-BR", () => describer.PasswordRequiresLower());

        pt.Code.ShouldBe("PasswordRequiresLower");
        pt.Description.ShouldBe("Passwords must have at least one lowercase ('a'-'z').");
    }
}
