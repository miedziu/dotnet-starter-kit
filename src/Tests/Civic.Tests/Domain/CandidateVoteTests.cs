using FSH.Modules.Civic.Domain;

namespace Civic.Tests.Domain;

public sealed class CandidateVoteTests
{
    [Fact]
    public void Cast_Stores_The_Chosen_Candidate()
    {
        Guid candidateId = Guid.NewGuid();

        CandidateVote vote = CandidateVote.Cast("2027-parliamentary", 42, candidateId);

        vote.ElectionId.ShouldBe("2027-parliamentary");
        vote.UserIntId.ShouldBe(42);
        vote.CandidateId.ShouldBe(candidateId);
        vote.UpdatedAtUtc.ShouldBeNull();
    }

    [Fact]
    public void MoveTo_Replaces_The_Target()
    {
        CandidateVote vote = CandidateVote.Cast("2027-parliamentary", 42, Guid.NewGuid());
        Guid next = Guid.NewGuid();

        vote.MoveTo(next);

        vote.CandidateId.ShouldBe(next);
        vote.UpdatedAtUtc.ShouldNotBeNull();
    }

    [Fact]
    public void Cast_Rejects_Empty_Ids()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => CandidateVote.Cast("2027-parliamentary", 0, Guid.NewGuid()));
        Should.Throw<ArgumentOutOfRangeException>(() => CandidateVote.Cast("2027-parliamentary", 42, Guid.Empty));
        Should.Throw<ArgumentException>(() => CandidateVote.Cast(" ", 42, Guid.NewGuid()));
    }
}
