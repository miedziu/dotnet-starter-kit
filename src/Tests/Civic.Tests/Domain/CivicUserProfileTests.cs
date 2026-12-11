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
    public void CompleteRegistration_Requires_All_Names()
    {
        CivicUserProfile profile = CivicUserProfile.StartRegistration(
            UserIntId, "token", DateTime.UtcNow.AddHours(1));

        Should.Throw<ArgumentException>(() => profile.CompleteRegistration("handle", " ", "Nowak"));
    }
}
