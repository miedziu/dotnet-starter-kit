using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Points;

namespace Civic.Tests.Domain;

public sealed class ReferralPointVoteTests
{
    [Theory]
    [InlineData(10, 15.0, 10)]
    [InlineData(11, 15.0, 15)]
    [InlineData(11, 15.4, 15)]
    [InlineData(11, 15.5, 16)]
    [InlineData(25, 1.0, 10)]
    [InlineData(25, 99.0, 20)]
    public void ComputeReferralValue_Uses_Rounded_Average_After_Threshold(
        int voteCount,
        double average,
        int expected)
    {
        CivicPointsCalculator.ComputeReferralValue(voteCount, average).ShouldBe(expected);
    }

    [Fact]
    public void Cast_Rejects_Out_Of_Range_Values()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => ReferralPointVote.Cast(Guid.NewGuid(), 9));
        Should.Throw<ArgumentOutOfRangeException>(() => ReferralPointVote.Cast(Guid.NewGuid(), 21));
    }

    [Fact]
    public void Change_Updates_Value_And_Timestamp()
    {
        ReferralPointVote vote = ReferralPointVote.Cast(Guid.NewGuid(), 12);

        vote.Change(18);

        vote.Value.ShouldBe(18);
        vote.UpdatedAtUtc.ShouldNotBeNull();
    }
}
