using FSH.Modules.Civic.Domain;

namespace Civic.Tests.Domain;

public sealed class CivicReferralTests
{
    [Fact]
    public void Create_Carries_ReferrerUser_And_NewReferredUser_IntIds()
    {
        CivicReferral referral = CivicReferral.Create(11, 22);

        referral.ReferrerUserIntId.ShouldBe(11);
        referral.NewReferredUserIntId.ShouldBe(22);
    }

    [Fact]
    public void Create_Rejects_Self_Referral()
    {
        Should.Throw<ArgumentException>(() => CivicReferral.Create(7, 7));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(-1, 1)]
    [InlineData(1, -1)]
    public void Create_Rejects_NonPositive_Ids(int referrerUserIntId, int newReferredUserIntId)
    {
        Should.Throw<ArgumentOutOfRangeException>(
            () => CivicReferral.Create(referrerUserIntId, newReferredUserIntId));
    }
}
