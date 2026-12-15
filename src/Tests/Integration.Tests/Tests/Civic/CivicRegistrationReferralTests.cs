using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Shared.Multitenancy;
using FSH.Modules.Civic.Data;
using FSH.Modules.Identity.Contracts.Services;
using Integration.Tests.Infrastructure;
using Integration.Tests.Infrastructure.Extensions;

namespace Integration.Tests.Tests.Civic;

[Collection(FshCollectionDefinition.Name)]
public sealed class CivicRegistrationReferralTests
{
    private readonly FshWebApplicationFactory _factory;

    public CivicRegistrationReferralTests(FshWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Registration_Should_Record_Referrals_For_Each_Resolved_ReferrerUser()
    {
        // Arrange - two completed referrer users (a referrer user must be complete before
        // a later step 1 can resolve their handle).
        string unique = Guid.NewGuid().ToString("N")[..8];
        string referrerUserAHandle = $"refa{unique}";
        string referrerUserBHandle = $"refb{unique}";
        string newReferredHandle = $"new{unique}";

        (Guid referrerUserAId, string referrerUserAToken) =
            await CompleteRegistrationAsync(referrerUserAHandle, referralUserNames: null);
        (Guid referrerUserBId, string referrerUserBToken) =
            await CompleteRegistrationAsync(referrerUserBHandle, referralUserNames: null);

        // Act - register the new referred user with a mixed list: a case variant of
        // A's handle, an unknown handle, B's handle, and A again (duplicate).
        (Guid newReferredUserId, _) = await CompleteRegistrationAsync(
            newReferredHandle,
            referralUserNames:
            [
                referrerUserAHandle.ToUpperInvariant(),
                $"ghost{unique}",
                referrerUserBHandle,
                referrerUserAHandle,
            ]);

        // Assert - exactly one referral row per resolved referrer user (rows are
        // created at the new referred user's step 1). Tenant context is set
        // inline in this method (it is AsyncLocal and would not survive an
        // awaited helper).
        using var assertScope = _factory.Services.CreateScope();
        var assertTenant = await assertScope.ServiceProvider
            .GetRequiredService<IMultiTenantStore<AppTenantInfo>>()
            .GetAsync(TestConstants.RootTenantId);
        assertScope.ServiceProvider.GetRequiredService<IMultiTenantContextSetter>()
            .MultiTenantContext = new MultiTenantContext<AppTenantInfo>(assertTenant);

        var db = assertScope.ServiceProvider.GetRequiredService<CivicDbContext>();
        var identityIntIds = assertScope.ServiceProvider.GetRequiredService<IUserIntIdResolver>();
        var profileIntIds = new Dictionary<Guid, int>();
        foreach (Guid userId in new[] { referrerUserAId, referrerUserBId, newReferredUserId })
        {
            profileIntIds[userId] = await identityIntIds.GetIntIdAsync(userId.ToString());
        }

        var existingProfiles = await db.UserProfiles
            .AsNoTracking()
            .Where(p => profileIntIds.Values.Contains(p.Id))
            .CountAsync();
        existingProfiles.ShouldBe(3);

        profileIntIds.Values.ShouldAllBe(i => i > 0);

        var referrals = await db.Referrals
            .AsNoTracking()
            .Where(r => r.NewReferredUserIntId == profileIntIds[newReferredUserId])
            .ToListAsync();

        referrals.Count.ShouldBe(2);
        referrals.Select(r => r.ReferrerUserIntId).ShouldContain(profileIntIds[referrerUserAId]);
        referrals.Select(r => r.ReferrerUserIntId).ShouldContain(profileIntIds[referrerUserBId]);

        // Each referrer user earns the full current value for this referral.
        // The value itself is global (shared vote count), so compare against
        // the reported point value rather than a fixed number; the balance
        // additionally carries the 5 Base points granted on completion.
        MyPointsResponse pointsA = await GetMyPointsAsync(referrerUserAToken);
        pointsA.ReferralCount.ShouldBe(1);
        pointsA.Balance.ShouldBe(pointsA.ReferralPointValue + 5);

        MyPointsResponse pointsB = await GetMyPointsAsync(referrerUserBToken);
        pointsB.ReferralCount.ShouldBe(1);
        pointsB.Balance.ShouldBe(pointsB.ReferralPointValue + 5);
    }

    private async Task<(Guid UserId, string AccessToken)> CompleteRegistrationAsync(
        string handle,
        string[]? referralUserNames)
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("tenant", TestConstants.RootTenantId);

        var step1Response = await client.PostAsJsonAsync(
            "/api/v1/civic/registration/step1",
            new
            {
                email = $"civic-{handle}@example.com",
                password = "Test@1234!",
                confirmPassword = "Test@1234!",
                phoneNumber = (string?)null,
                referralUserNames,
                termsAccepted = true,
                privacyAccepted = true,
            });
        step1Response.StatusCode.ShouldBe(
            HttpStatusCode.OK,
            await step1Response.Content.ReadAsStringAsync());
        var started = await step1Response.DeserializeAsync<RegistrationStartedResponse>();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", started.AccessToken);
        client.DefaultRequestHeaders.Add("X-Registration-Token", started.RegistrationToken);

        // Bolesławiec TERC chain (seed CSV): woj 2, powiat 201, commune 201011.
        var step2Response = await client.PutAsJsonAsync(
            "/api/v1/civic/registration/step2",
            new { voivodeshipCode = 2, districtCode = 201, communeCode = 201011 });
        step2Response.StatusCode.ShouldBe(
            HttpStatusCode.OK,
            await step2Response.Content.ReadAsStringAsync());

        var step3Response = await client.PutAsJsonAsync(
            "/api/v1/civic/registration/step3",
            new
            {
                userName = handle,
                firstName = "Jan",
                lastName = "Kowalski",
                phoneNumber = (string?)null,
            });
        step3Response.StatusCode.ShouldBe(
            HttpStatusCode.OK,
            await step3Response.Content.ReadAsStringAsync());

        return (started.UserId, started.AccessToken);
    }

    private async Task<MyPointsResponse> GetMyPointsAsync(string accessToken)
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("tenant", TestConstants.RootTenantId);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);

        var response = await client.GetAsync("/api/v1/civic/points/me");
        response.StatusCode.ShouldBe(
            HttpStatusCode.OK,
            await response.Content.ReadAsStringAsync());
        return await response.DeserializeAsync<MyPointsResponse>();
    }

    private sealed record RegistrationStartedResponse(
        Guid UserId,
        string RegistrationToken,
        string AccessToken);

    private sealed record MyPointsResponse(int Balance, int ReferralCount, int ReferralPointValue);
}
