using FSH.Modules.Civic.Domain;

namespace Civic.Tests.Domain;

public sealed class CivicUserProfileTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    [Fact]
    public void StartRegistration_Creates_An_Incomplete_Profile()
    {
        DateTime expires = DateTime.UtcNow.AddHours(1);

        CivicUserProfile profile = CivicUserProfile.StartRegistration(UserId, "token", expires, null);

        profile.Id.ShouldBe(UserId);
        profile.IsRegistrationComplete.ShouldBeFalse();
        profile.RegistrationToken.ShouldBe("token");
        profile.IsTokenValid("token", DateTime.UtcNow).ShouldBeTrue();
    }

    [Fact]
    public void Token_Is_Invalid_When_Expired_Or_Mismatched()
    {
        DateTime now = DateTime.UtcNow;
        CivicUserProfile profile = CivicUserProfile.StartRegistration(UserId, "token", now.AddMinutes(-1), null);

        profile.IsTokenValid("token", now).ShouldBeFalse();
        profile.IsTokenValid("other", now.AddMinutes(1)).ShouldBeFalse();
    }

    [Fact]
    public void CompleteRegistration_Sets_DisplayName_And_Clears_Token()
    {
        CivicUserProfile profile = CivicUserProfile.StartRegistration(
            UserId, "token", DateTime.UtcNow.AddHours(1), null);

        profile.CompleteRegistration("jan.nowak", "Jan", "Nowak");

        profile.IsRegistrationComplete.ShouldBeTrue();
        profile.UserName.ShouldBe("jan.nowak");
        profile.DisplayName.ShouldBe("Jan Nowak");
        profile.RegistrationToken.ShouldBeNull();
        profile.IsTokenValid("token", DateTime.UtcNow).ShouldBeFalse();
    }

    [Fact]
    public void CompleteRegistration_Requires_All_Names()
    {
        CivicUserProfile profile = CivicUserProfile.StartRegistration(
            UserId, "token", DateTime.UtcNow.AddHours(1), null);

        Should.Throw<ArgumentException>(() => profile.CompleteRegistration("handle", " ", "Nowak"));
    }

    [Fact]
    public void Referrer_Is_Carried_From_Step_One()
    {
        Guid referrer = Guid.NewGuid();

        CivicUserProfile profile = CivicUserProfile.StartRegistration(
            UserId, "token", DateTime.UtcNow.AddHours(1), referrer);

        profile.ReferredByUserId.ShouldBe(referrer);
    }
}
