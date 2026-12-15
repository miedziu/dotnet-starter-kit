using System.Net.Http.Headers;
using Integration.Tests.Infrastructure;
using Integration.Tests.Infrastructure.Extensions;

namespace Integration.Tests.Tests.Civic;

/// <summary>
/// ADR-0006 sentiment flow over HTTP: private identity, public anonymous
/// notes, 30s change cooldown, Admin-only attribution/deletion with the
/// one-off −5 reputation penalty (applied on note delete, not again on
/// vote delete).
/// </summary>
[Collection(FshCollectionDefinition.Name)]
public sealed class CivicSentimentVisibilityTests
{
    private readonly FshWebApplicationFactory _factory;
    private readonly AuthHelper _auth;

    public CivicSentimentVisibilityTests(FshWebApplicationFactory factory)
    {
        _factory = factory;
        _auth = new AuthHelper(factory);
    }

    [Fact]
    public async Task Sentiment_Should_Be_Private_With_PublicAnonymousNote_And_AdminPenaltyOnce()
    {
        // Arrange - candidate owner + voter, both completed in the Bolesławiec chain.
        string unique = Guid.NewGuid().ToString("N")[..8];
        string voterHandle = $"voter{unique}";

        (_, string ownerToken) = await CompleteRegistrationAsync($"owner{unique}");
        (_, string voterToken) = await CompleteRegistrationAsync(voterHandle);

        Guid candidateId = await CreateCandidateAsync(ownerToken, $"Kandydat {unique}");

        // Act - voter records Dislike with a note.
        using var voterClient = AuthedClient(voterToken);
        var castResponse = await voterClient.PostAsJsonAsync(
            $"/api/v1/civic/candidates/{candidateId}/sentiment",
            new { sentiment = "Dislike", note = "Za mało konkretów" });
        castResponse.StatusCode.ShouldBe(
            HttpStatusCode.OK,
            await castResponse.Content.ReadAsStringAsync());
        var summary = await castResponse.DeserializeAsync<SentimentSummaryResponse>();
        summary.DislikeCount.ShouldBe(1);
        summary.MySentiment.ShouldBe("Dislike");

        // Immediate change hits the 30s cooldown.
        var cooldownResponse = await voterClient.PostAsJsonAsync(
            $"/api/v1/civic/candidates/{candidateId}/sentiment",
            new { sentiment = "Like", note = (string?)null });
        cooldownResponse.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);

        // Anonymous aggregate + public note carries no author identity.
        using var anonClient = _factory.CreateClient();
        anonClient.DefaultRequestHeaders.Add("tenant", TestConstants.RootTenantId);
        var anonSummary = await anonClient.GetAsync($"/api/v1/civic/candidates/{candidateId}/sentiment");
        anonSummary.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await anonSummary.DeserializeAsync<SentimentSummaryResponse>()).MySentiment
            .ShouldBe("None");

        var notesResponse = await anonClient.GetAsync($"/api/v1/civic/candidates/{candidateId}/sentiment/notes");
        notesResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        string notesRaw = await notesResponse.Content.ReadAsStringAsync();
        notesRaw.ShouldNotContain(voterHandle);
        notesRaw.ShouldNotContain("Kowalski");
        var notes = await notesResponse.DeserializeAsync<List<SentimentNoteResponse>>();
        notes.ShouldHaveSingleItem();
        notes[0].Sentiment.ShouldBe("Dislike");
        notes[0].Note.ShouldBe("Za mało konkretów");

        // Admin sees the attributed row; deleting the note charges −5 once.
        using var adminClient = await _auth.CreateRootAdminClientAsync();
        var adminRows = await (await adminClient.GetAsync(
                $"/api/v1/civic/candidates/{candidateId}/sentiment/admin"))
            .DeserializeAsync<List<AdminSentimentResponse>>();
        adminRows.ShouldHaveSingleItem();
        adminRows[0].UserName.ShouldBe(voterHandle);
        Guid sentimentId = adminRows[0].Id;

        // A normal user (the voter) cannot use the admin list.
        var forbidden = await voterClient.GetAsync($"/api/v1/civic/candidates/{candidateId}/sentiment/admin");
        forbidden.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var deleteNote = await adminClient.DeleteAsync($"/api/v1/civic/candidate-sentiment/{sentimentId}/note");
        deleteNote.StatusCode.ShouldBe(HttpStatusCode.OK, await deleteNote.Content.ReadAsStringAsync());

        var voterProfile = await (await voterClient.GetAsync("/api/v1/civic/profile/me"))
            .DeserializeAsync<ProfileResponse>();
        voterProfile.Reputation.ShouldBe(-4); // started at 1, −5 once

        // Note gone publicly, vote still counted; deleting the vote does not re-penalise.
        var notesAfter = await (await anonClient.GetAsync(
                $"/api/v1/civic/candidates/{candidateId}/sentiment/notes"))
            .DeserializeAsync<List<SentimentNoteResponse>>();
        notesAfter.ShouldBeEmpty();

        var deleteVote = await adminClient.DeleteAsync($"/api/v1/civic/candidate-sentiment/{sentimentId}");
        deleteVote.StatusCode.ShouldBe(HttpStatusCode.OK, await deleteVote.Content.ReadAsStringAsync());

        var voterProfileAfter = await (await voterClient.GetAsync("/api/v1/civic/profile/me"))
            .DeserializeAsync<ProfileResponse>();
        voterProfileAfter.Reputation.ShouldBe(-4);

        var finalSummary = await (await anonClient.GetAsync(
                $"/api/v1/civic/candidates/{candidateId}/sentiment"))
            .DeserializeAsync<SentimentSummaryResponse>();
        finalSummary.DislikeCount.ShouldBe(0);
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

    private sealed record SentimentSummaryResponse(
        Guid CandidateId,
        int LikeCount,
        int DislikeCount,
        string MySentiment,
        string? MyNote);

    private sealed record SentimentNoteResponse(string Sentiment, string Note);

    private sealed record AdminSentimentResponse(
        Guid Id,
        Guid CandidateId,
        string? UserName,
        string? DisplayName,
        string Sentiment,
        string? Note,
        DateTime CreatedAtUtc,
        DateTime UpdatedAtUtc);

    private sealed record ProfileResponse(int Reputation);
}
