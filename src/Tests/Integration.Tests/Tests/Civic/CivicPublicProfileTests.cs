using System.Net.Http.Headers;
using Integration.Tests.Infrastructure;
using Integration.Tests.Infrastructure.Extensions;

namespace Integration.Tests.Tests.Civic;

/// <summary>
/// Public user profile by handle: basic data, publicly attributed votes
/// listed, private votes only as counts, sentiment only as anonymous totals.
/// </summary>
[Collection(FshCollectionDefinition.Name)]
public sealed class CivicPublicProfileTests
{
    private readonly FshWebApplicationFactory _factory;

    public CivicPublicProfileTests(FshWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task PublicProfile_Should_ListPublicVotes_CountPrivateVotes_AndHideUnknown()
    {
        // Arrange - voter + candidate owner, both completed in the Bolesławiec chain.
        string unique = Guid.NewGuid().ToString("N")[..8];
        string voterHandle = $"pubvoter{unique}";

        (_, string voterToken) = await CompleteRegistrationAsync(voterHandle);
        (_, string ownerToken) = await CompleteRegistrationAsync($"pubowner{unique}");
        Guid candidateId = await CreateCandidateAsync(ownerToken, $"Kandydat {unique}");

        using var voterClient = AuthedClient(voterToken);
        using var anonClient = _factory.CreateClient();
        anonClient.DefaultRequestHeaders.Add("tenant", TestConstants.RootTenantId);

        // Two country-scoped published starter proposals: one public vote, one private.
        var proposalsResponse = await anonClient.GetAsync(
            "/api/v1/civic/proposals?scopeLevel=Country&pageSize=2");
        proposalsResponse.StatusCode.ShouldBe(
            HttpStatusCode.OK,
            await proposalsResponse.Content.ReadAsStringAsync());
        var proposals = await proposalsResponse.DeserializeAsync<PagedProposalsResponse>();
        proposals.Items.Count.ShouldBeGreaterThanOrEqualTo(2);
        (Guid publicProposalId, string publicTitle) = (proposals.Items[0].Id, proposals.Items[0].Title);
        (Guid privateProposalId, string privateTitle) = (proposals.Items[1].Id, proposals.Items[1].Title);

        var publicVote = await voterClient.PostAsJsonAsync(
            $"/api/v1/civic/proposals/{publicProposalId}/vote",
            new { voted = true, isPublic = true });
        publicVote.StatusCode.ShouldBe(HttpStatusCode.OK, await publicVote.Content.ReadAsStringAsync());

        var privateVote = await voterClient.PostAsJsonAsync(
            $"/api/v1/civic/proposals/{privateProposalId}/vote",
            new { voted = true, isPublic = false });
        privateVote.StatusCode.ShouldBe(HttpStatusCode.OK, await privateVote.Content.ReadAsStringAsync());

        // Public candidate vote + anonymous Like sentiment.
        var candidateVote = await voterClient.PutAsync(
            $"/api/v1/civic/candidates/{candidateId}/vote?isPublic=true", null);
        candidateVote.StatusCode.ShouldBe(HttpStatusCode.OK, await candidateVote.Content.ReadAsStringAsync());

        var sentiment = await voterClient.PostAsJsonAsync(
            $"/api/v1/civic/candidates/{candidateId}/sentiment",
            new { sentiment = "Like", note = (string?)null });
        sentiment.StatusCode.ShouldBe(HttpStatusCode.OK, await sentiment.Content.ReadAsStringAsync());

        // Act - anonymous public profile.
        var response = await anonClient.GetAsync($"/api/v1/civic/users/{voterHandle}");
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        string raw = await response.Content.ReadAsStringAsync();
        var profile = await response.DeserializeAsync<PublicProfileResponse>();

        // Assert - basic data + counts, public lists, private titles nowhere.
        profile.UserName.ShouldBe(voterHandle);
        profile.RegistrationCompletedAtUtc.ShouldNotBeNull();
        profile.DistrictName.ShouldNotBeNullOrWhiteSpace();
        profile.ProposalVotesTotal.ShouldBe(2);
        profile.ProposalVotesPublic.ShouldBe(1);
        profile.ProposalVotesPrivate.ShouldBe(1);
        profile.ProposalVotes.ShouldHaveSingleItem();
        profile.ProposalVotes[0].Title.ShouldBe(publicTitle);
        raw.ShouldNotContain(privateTitle);

        profile.CandidateVotesTotal.ShouldBe(1);
        profile.CandidateVotesPublic.ShouldBe(1);
        profile.CandidateVotesPrivate.ShouldBe(0);
        profile.CandidateVotes.ShouldHaveSingleItem();
        profile.CandidateVotes[0].CandidateId.ShouldBe(candidateId);
        profile.CandidateVotes[0].IsCounted.ShouldBeTrue();

        profile.SentimentLikes.ShouldBe(1);
        profile.SentimentDislikes.ShouldBe(0);

        // Unknown handle is a plain 404.
        var missing = await anonClient.GetAsync($"/api/v1/civic/users/nope-{unique}");
        missing.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private HttpClient AuthedClient(string accessToken)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("tenant", TestConstants.RootTenantId);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    private async Task<(Guid UserId, string AccessToken)> CompleteRegistrationAsync(string handle)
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
                referralUserNames = (string[]?)null,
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

    private async Task<Guid> CreateCandidateAsync(string accessToken, string fullName)
    {
        using var client = AuthedClient(accessToken);
        var response = await client.PostAsJsonAsync(
            "/api/v1/civic/candidates",
            new { fullName, castVoteOnMe = false });
        response.StatusCode.ShouldBe(
            HttpStatusCode.OK,
            await response.Content.ReadAsStringAsync());
        return await response.DeserializeAsync<Guid>();
    }

    private sealed record RegistrationStartedResponse(
        Guid UserId,
        string RegistrationToken,
        string AccessToken);

    private sealed record PagedProposalsResponse(IReadOnlyList<ProposalItemResponse> Items);

    private sealed record ProposalItemResponse(Guid Id, string Title);

    private sealed record PublicProfileResponse(
        string UserName,
        string? DisplayName,
        DateTime CreatedAtUtc,
        DateTime? RegistrationCompletedAtUtc,
        sbyte Reputation,
        bool IsModerator,
        string? VoivodeshipName,
        string? DistrictName,
        string? CommuneName,
        string? ElectoralDistrictName,
        string? ElectoralDistrictCode,
        Guid? CandidateId,
        string? CandidateName,
        int ProposalVotesTotal,
        int ProposalVotesPublic,
        int ProposalVotesPrivate,
        int CandidateVotesTotal,
        int CandidateVotesPublic,
        int CandidateVotesPrivate,
        int SentimentLikes,
        int SentimentDislikes,
        IReadOnlyList<PublicProposalVoteResponse> ProposalVotes,
        IReadOnlyList<PublicCandidateVoteResponse> CandidateVotes);

    private sealed record PublicProposalVoteResponse(
        Guid ProposalId,
        string Title,
        string ScopeLevel,
        DateTime CreatedAtUtc);

    private sealed record PublicCandidateVoteResponse(
        Guid CandidateId,
        string CandidateName,
        string ElectionId,
        int Points,
        bool IsCounted,
        DateTime CreatedAtUtc);
}
