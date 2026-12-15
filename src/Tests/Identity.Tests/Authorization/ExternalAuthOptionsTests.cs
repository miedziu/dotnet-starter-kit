using FSH.Modules.Identity.Authorization;
using System.Collections.ObjectModel;

namespace Identity.Tests.Authorization;

/// <summary>
/// Tests for external provider configuration gating and the returnUrl
/// allow-list (open-redirect protection).
/// </summary>
public sealed class ExternalAuthOptionsTests
{
    private static ExternalAuthOptions CreateOptions() => new()
    {
        AllowedReturnOrigins = new Collection<string> { "http://localhost:5175" },
    };

    [Fact]
    public void GetConfiguredProviders_Should_BeEmpty_When_NoCredentials()
    {
        CreateOptions().GetConfiguredProviders().ShouldBeEmpty();
    }

    [Fact]
    public void GetConfiguredProviders_Should_IncludeOnlyFullyConfiguredProviders()
    {
        // Arrange
        ExternalAuthOptions options = CreateOptions();
        options.Google.ClientId = "google-id";
        options.Google.ClientSecret = "google-secret";
        options.Google.DisplayName = "Google";
        options.Facebook.ClientId = "facebook-id"; // no secret -> excluded
        options.GovPl.Authority = "https://login.example";
        options.GovPl.ClientId = "gov-id";
        options.GovPl.ClientSecret = "gov-secret";

        // Act
        var providers = options.GetConfiguredProviders();

        // Assert
        providers.Select(p => p.Id).ShouldBe(["google", "govpl"]);
        options.FindProvider("GOOGLE")!.Scheme.ShouldBe(ExternalAuthSchemes.Google);
        options.FindProvider("facebook").ShouldBeNull();
        options.FindProvider(null).ShouldBeNull();
    }

    [Theory]
    [InlineData("http://localhost:5175/zaloguj-oauth", "http://localhost:5175/zaloguj-oauth")]
    [InlineData("http://LOCALHOST:5175/konto?x=1", "http://localhost:5175/konto?x=1")]
    public void TryValidateReturnUrl_Should_AcceptAllowListedOrigin(string returnUrl, string expected)
    {
        CreateOptions().TryValidateReturnUrl(returnUrl, out string validated).ShouldBeTrue();
        validated.ShouldBe(expected);
    }

    [Theory]
    [InlineData("https://evil.example/zaloguj-oauth")]
    [InlineData("http://localhost:9999/zaloguj-oauth")]
    [InlineData("http://localhost:5175.evil.example/")]
    [InlineData("/zaloguj-oauth")]
    [InlineData("")]
    [InlineData(null)]
    public void TryValidateReturnUrl_Should_RejectAnythingElse(string? returnUrl)
    {
        CreateOptions().TryValidateReturnUrl(returnUrl, out string validated).ShouldBeFalse();
        validated.ShouldBeEmpty();
    }

    [Fact]
    public void GetDefaultReturnUrl_Should_UseFirstAllowedOrigin()
    {
        CreateOptions().GetDefaultReturnUrl().ToString()
            .ShouldBe("http://localhost:5175/zaloguj-oauth");
    }
}
