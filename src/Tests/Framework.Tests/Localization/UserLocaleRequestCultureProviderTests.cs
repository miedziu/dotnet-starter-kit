using System.Globalization;
using System.Security.Claims;
using FSH.Framework.Web.Localization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Framework.Tests.Localization;

public sealed class UserLocaleRequestCultureProviderTests
{
    private static IOptions<RequestLocalizationOptions> BuildOptions(string? configuredDefault = null)
    {
        var data = configuredDefault is null
            ? new Dictionary<string, string?>()
            : new Dictionary<string, string?> { ["LocalizationOptions:DefaultCulture"] = configuredDefault };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(data).Build();
        var services = new ServiceCollection();
        services.AddHeroLocalization(configuration);
        return services.BuildServiceProvider().GetRequiredService<IOptions<RequestLocalizationOptions>>();
    }

    private static DefaultHttpContext BuildContext(string? claim, string? header, string? query)
    {
        var context = new DefaultHttpContext();
        if (claim is not null)
        {
            context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("locale", claim)], "test"));
        }

        if (header is not null)
        {
            context.Request.Headers.AcceptLanguage = header;
        }

        if (query is not null)
        {
            context.Request.QueryString = new QueryString($"?culture={query}");
        }

        return context;
    }

    // Full culture-provider chain: Query -> user locale claim -> Accept-Language -> configured default -> en-US.
    [Theory]
    [InlineData("pt-BR", "en-US", null, "pt-BR")]    // supported claim wins over the header
    [InlineData("pl-PL", "en-US", null, "pl-PL")]    // supported pl-PL claim wins over the header
    [InlineData(null, "pt-BR", null, "pt-BR")]       // header used when there is no claim
    [InlineData(null, "pl-PL", null, "pl-PL")]       // pl-PL header used when there is no claim
    [InlineData(null, null, null, "en-US")]          // nothing set -> default fallback
    [InlineData("xx-YY", "pt-BR", null, "pt-BR")]    // unsupported claim ignored -> falls to header
    [InlineData(null, "pt-BR", "en-US", "en-US")]    // explicit query override wins over everything
    [InlineData(null, "pt", null, "en-US")]          // bare pt is not a supported tag -> default
    [InlineData(null, "pt-PT", null, "en-US")]       // unsupported variant -> default, never pt-BR
    public async Task Resolves_expected_culture_through_chain(string? claim, string? header, string? query, string expected)
    {
        var options = BuildOptions();
        var context = BuildContext(claim, header, query);

        string? resolved = null;
        var middleware = new RequestLocalizationMiddleware(
            _ => { resolved = CultureInfo.CurrentUICulture.Name; return Task.CompletedTask; },
            options,
            NullLoggerFactory.Instance);

        var previous = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        try
        {
            await middleware.Invoke(context);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous.Item1;
            CultureInfo.CurrentUICulture = previous.Item2;
        }

        resolved.ShouldBe(expected);
    }

    // Localization negotiates the UI culture ONLY. CurrentCulture must stay invariant no matter what
    // the request asks for, so no endpoint's ToString()/Parse()/interpolation shifts per request. Runs
    // the real RequestLocalizationMiddleware, because this property comes out of the interaction
    // between DefaultRequestCulture and a null SupportedCultures, not out of our provider.
    [Theory]
    [InlineData("pt-BR", null, null, "pt-BR")]       // claim
    [InlineData(null, "pt-BR", null, "pt-BR")]       // header
    [InlineData(null, null, "pt-BR", "pt-BR")]       // query override
    [InlineData(null, null, null, "en-US")]          // nothing set
    public async Task Formatting_culture_stays_invariant_while_ui_culture_negotiates(
        string? claim, string? header, string? query, string expectedUiCulture)
    {
        var options = BuildOptions();
        var context = BuildContext(claim, header, query);

        string? formattingCulture = null;
        string? uiCulture = null;
        var middleware = new RequestLocalizationMiddleware(
            _ =>
            {
                formattingCulture = CultureInfo.CurrentCulture.Name;
                uiCulture = CultureInfo.CurrentUICulture.Name;
                return Task.CompletedTask;
            },
            options,
            NullLoggerFactory.Instance);

        var previous = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("pt-BR");
            await middleware.Invoke(context);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous.Item1;
            CultureInfo.CurrentUICulture = previous.Item2;
        }

        uiCulture.ShouldBe(expectedUiCulture);
        formattingCulture.ShouldBe(
            string.Empty,
            "CurrentCulture must be the invariant culture; a negotiated formatting culture would shift "
                + "number and date rendering for every endpoint in the request.");
    }

    // With no claim/header/query, the configured default (appsettings LocalizationOptions:DefaultCulture)
    // is the culture anonymous requests negotiate — pl-PL for this product. An unsupported configured
    // value would be discarded by AddHeroLocalization and fall back to en-US instead.
    [Fact]
    public async Task Resolves_configured_default_when_client_sends_no_culture()
    {
        var options = BuildOptions("pl-PL");
        var context = BuildContext(claim: null, header: null, query: null);

        string? resolved = null;
        var middleware = new RequestLocalizationMiddleware(
            _ => { resolved = CultureInfo.CurrentUICulture.Name; return Task.CompletedTask; },
            options,
            NullLoggerFactory.Instance);

        var previous = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        try
        {
            await middleware.Invoke(context);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous.Item1;
            CultureInfo.CurrentUICulture = previous.Item2;
        }

        resolved.ShouldBe("pl-PL");
    }

    // The custom provider in isolation: emit the claim only when supported, otherwise fall through (null).
    [Theory]
    [InlineData("pt-BR", "pt-BR")]
    [InlineData("pl-PL", "pl-PL")]
    [InlineData("en-US", "en-US")]
    [InlineData("xx-YY", null)]
    [InlineData(null, null)]
    public async Task Provider_returns_claim_only_when_supported(string? claim, string? expected)
    {
        var context = BuildContext(claim, header: null, query: null);
        var result = await new UserLocaleRequestCultureProvider().DetermineProviderCultureResult(context);
        (result?.Cultures[0].Value).ShouldBe(expected);
    }
}
