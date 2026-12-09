using FSH.Modules.Civic.Domain;

namespace Civic.Tests.Domain;

public sealed class RepresentativeVoteTests
{
    [Fact]
    public void Cast_Stores_The_Chosen_Representative()
    {
        Guid userId = Guid.NewGuid();
        Guid representativeId = Guid.NewGuid();

        RepresentativeVote vote = RepresentativeVote.Cast(userId, representativeId);

        vote.UserId.ShouldBe(userId);
        vote.RepresentativeId.ShouldBe(representativeId);
        vote.UpdatedAtUtc.ShouldBeNull();
    }

    [Fact]
    public void MoveTo_Replaces_The_Target()
    {
        RepresentativeVote vote = RepresentativeVote.Cast(Guid.NewGuid(), Guid.NewGuid());
        Guid next = Guid.NewGuid();

        vote.MoveTo(next);

        vote.RepresentativeId.ShouldBe(next);
        vote.UpdatedAtUtc.ShouldNotBeNull();
    }

    [Fact]
    public void Cast_Rejects_Empty_Ids()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => RepresentativeVote.Cast(Guid.Empty, Guid.NewGuid()));
        Should.Throw<ArgumentOutOfRangeException>(() => RepresentativeVote.Cast(Guid.NewGuid(), Guid.Empty));
    }
}
