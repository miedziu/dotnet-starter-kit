using Integration.Tests.Infrastructure;
using Integration.Tests.Infrastructure.Extensions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Integration.Tests.Tests.Authentication;

/// <summary>
/// External sign-in endpoints without provider credentials configured (the
/// test host ships empty client ids): the provider list is empty, login
/// starts answer 404, and the callback bounces to the portal with an error
/// fragment instead of issuing tokens.
/// </summary>
[Collection(FshCollectionDefinition.Name)]
public sealed class ExternalAuthEndpointTests
{
    private readonly FshWebApplicationFactory _factory;

    public ExternalAuthEndpointTests(FshWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private HttpClient AnonymousClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("tenant", TestConstants.RootTenantId);
        return client;
    }

    [Fact]
    public async Task Providers_Should_ReturnEmptyList_When_Unconfigured()
    {
        using var client = AnonymousClient();

        var response = await client.GetAsync("/api/v1/identity/auth/providers");
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());

        var providers = await response.DeserializeAsync<List<ExternalProviderResponse>>();
        providers.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("google")]
    [InlineData("facebook")]
    [InlineData("govpl")]
    public async Task Login_Should_ReturnNotFound_When_ProviderUnconfigured(string provider)
    {
        using var client = AnonymousClient();

        var response = await client.GetAsync(
            $"/api/v1/identity/auth/login/{provider}?returnUrl={Uri.EscapeDataString("http://localhost:5175/zaloguj-oauth")}");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Callback_WithoutExternalCookie_Should_RedirectWithErrorFragment()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });
        client.DefaultRequestHeaders.Add("tenant", TestConstants.RootTenantId);

        var response = await client.GetAsync(
            $"/api/v1/identity/auth/callback?returnUrl={Uri.EscapeDataString("http://localhost:5175/zaloguj-oauth")}",
            HttpCompletionOption.ResponseHeadersRead);

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location!.ToString()
            .ShouldStartWith("http://localhost:5175/zaloguj-oauth#error=");
    }

    private sealed record ExternalProviderResponse(string Id, string DisplayName);
}
