using FSH.Modules.Civic.Domain;

namespace Civic.Tests.Domain;

public sealed class ProposalTests
{
    [Fact]
    public void Publish_Should_TrimFields_And_OpenVoting()
    {
        // Act
        Proposal proposal = Proposal.Publish("  Publish records  ", "  Full text.  ");

        // Assert
        proposal.Title.ShouldBe("Publish records");
        proposal.Description.ShouldBe("Full text.");
        proposal.IsOpenAt(DateTime.UtcNow).ShouldBeTrue();
        proposal.IsDeleted.ShouldBeFalse();
        proposal.Id.ShouldNotBe(Guid.Empty);
        proposal.CreatedAtUtc.Kind.ShouldBe(DateTimeKind.Utc);
    }

    [Fact]
    public void Publish_Should_Throw_When_Title_Blank()
    {
        Should.Throw<ArgumentException>(() => Proposal.Publish("   ", "text"));
    }

    [Fact]
    public void Publish_Should_Throw_When_Description_Blank()
    {
        Should.Throw<ArgumentException>(() => Proposal.Publish("title", "   "));
    }

    [Fact]
    public void Close_Should_BeIdempotent()
    {
        Proposal proposal = Proposal.Publish("title", "text");

        proposal.Close();
        proposal.Close();

        proposal.IsOpenAt(DateTime.UtcNow).ShouldBeFalse();
        proposal.UpdatedAtUtc.ShouldNotBeNull();
    }

    [Fact]
    public void Reopen_Should_BeIdempotent()
    {
        Proposal proposal = Proposal.Publish("title", "text");
        proposal.Close();

        proposal.Reopen();
        proposal.Reopen();

        proposal.IsOpenAt(DateTime.UtcNow).ShouldBeTrue();
    }

    [Fact]
    public void Update_Should_ReplaceText_And_KeepVotingState()
    {
        Proposal proposal = Proposal.Publish("title", "text");
        proposal.Close();

        proposal.Update("  new title  ", "  new text  ");

        proposal.Title.ShouldBe("new title");
        proposal.Description.ShouldBe("new text");
        proposal.IsOpenAt(DateTime.UtcNow).ShouldBeFalse();
        proposal.UpdatedAtUtc.ShouldNotBeNull();
    }

    [Fact]
    public void Restore_Should_ClearSoftDeleteMarkers()
    {
        Proposal proposal = Proposal.Publish("title", "text");
        typeof(Proposal).GetProperty(nameof(Proposal.IsDeleted))!
            .SetValue(proposal, true);

        proposal.Restore();

        proposal.IsDeleted.ShouldBeFalse();
        proposal.DeletedOnUtc.ShouldBeNull();
        proposal.DeletedBy.ShouldBeNull();
    }
}
