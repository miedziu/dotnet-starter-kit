using FSH.Modules.Civic.Domain;

namespace Civic.Tests.Domain;

public sealed class CivicUserProfileTests
{
    private const int UserIntId = 42;

    [Fact]
    public void StartRegistration_Creates_An_Incomplete_Profile()
    {
        DateTime expires = DateTime.UtcNow.AddHours(1);

        CivicUserProfile profile = CivicUserProfile.StartRegistration(UserIntId, "token", expires);

        profile.Id.ShouldBe(UserIntId);
        profile.IsRegistrationComplete.ShouldBeFalse();
        profile.RegistrationToken.ShouldBe("token");
        profile.IsTokenValid("token", DateTime.UtcNow).ShouldBeTrue();
    }

    [Fact]
    public void Token_Is_Invalid_When_Expired_Or_Mismatched()
    {
        DateTime now = DateTime.UtcNow;
        CivicUserProfile profile = CivicUserProfile.StartRegistration(UserIntId, "token", now.AddMinutes(-1));

        profile.IsTokenValid("token", now).ShouldBeFalse();
        profile.IsTokenValid("other", now.AddMinutes(1)).ShouldBeFalse();
    }

    [Fact]
    public void CompleteRegistration_Sets_DisplayName_And_Clears_Token()
    {
        CivicUserProfile profile = CivicUserProfile.StartRegistration(
            UserIntId, "token", DateTime.UtcNow.AddHours(1));

        profile.CompleteRegistration("jan.nowak", "Jan", "Nowak");

        profile.IsRegistrationComplete.ShouldBeTrue();
        profile.UserName.ShouldBe("jan.nowak");
        profile.DisplayName.ShouldBe("Jan Nowak");
        profile.RegistrationToken.ShouldBeNull();
        profile.IsTokenValid("token", DateTime.UtcNow).ShouldBeFalse();
    }

    [Fact]
    public void StartRegistration_Records_Document_Acceptance_When_Given()
    {
        var profile = CivicUserProfile.StartRegistration(
            UserIntId, "token", DateTime.UtcNow.AddHours(1),
            termsVersion: CivicUserProfile.CurrentDocumentVersion,
            privacyVersion: CivicUserProfile.CurrentDocumentVersion,
            acceptedIpAddress: "203.0.113.7");

        profile.TermsVersion.ShouldBe(CivicUserProfile.CurrentDocumentVersion);
        profile.PrivacyVersion.ShouldBe(CivicUserProfile.CurrentDocumentVersion);
        profile.DocumentsAcceptedAtUtc.ShouldNotBeNull();
        profile.DocumentsAcceptedIpAddress.ShouldBe("203.0.113.7");
    }

    [Fact]
    public void Erasure_Request_Is_Cancellable_And_Due_After_Grace()
    {
        var requestedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var profile = CivicUserProfile.StartRegistration(UserIntId, "token", requestedAt.AddHours(1));

        profile.RequestErasure(requestedAt);

        profile.DeletionRequestedAtUtc.ShouldBe(requestedAt);
        profile.ErasureDue(requestedAt.AddDays(CivicUserProfile.ErasureGraceDays - 1)).ShouldBeFalse();
        profile.ErasureDue(requestedAt.AddDays(CivicUserProfile.ErasureGraceDays)).ShouldBeTrue();

        profile.CancelErasure(requestedAt.AddDays(1));
        profile.DeletionRequestedAtUtc.ShouldBeNull();
        profile.ErasureDue(requestedAt.AddDays(31)).ShouldBeFalse();
    }

    [Fact]
    public void CreateErasedTombstone_Is_Incomplete_And_Unattributable()
    {
        var now = DateTime.UtcNow;

        var tombstone = CivicUserProfile.CreateErasedTombstone(1_500_000_000, now);

        tombstone.IsErasedTombstone.ShouldBeTrue();
        tombstone.IsRegistrationComplete.ShouldBeFalse();
        tombstone.DisplayName.ShouldBe("Usunięty użytkownik");
        tombstone.ErasureDue(now.AddDays(365)).ShouldBeFalse();
    }

    [Fact]
    public void CompleteRegistration_Requires_All_Names()
    {
        CivicUserProfile profile = CivicUserProfile.StartRegistration(
            UserIntId, "token", DateTime.UtcNow.AddHours(1));

        Should.Throw<ArgumentException>(() => profile.CompleteRegistration("handle", " ", "Nowak"));
    }
}
