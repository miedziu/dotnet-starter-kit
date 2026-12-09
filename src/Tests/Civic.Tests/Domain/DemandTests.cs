using FSH.Modules.Civic.Domain;

namespace Civic.Tests.Domain;

public sealed class DemandTests
{
    [Fact]
    public void Publish_Should_TrimFields_And_OpenVoting()
    {
        // Act
        Demand demand = Demand.Publish("  Publish records  ", "  Full text.  ");

        // Assert
        demand.Title.ShouldBe("Publish records");
        demand.Description.ShouldBe("Full text.");
        demand.IsOpen.ShouldBeTrue();
        demand.IsDeleted.ShouldBeFalse();
        demand.Id.ShouldNotBe(Guid.Empty);
        demand.CreatedAtUtc.Kind.ShouldBe(DateTimeKind.Utc);
    }

    [Fact]
    public void Publish_Should_Throw_When_Title_Blank()
    {
        Should.Throw<ArgumentException>(() => Demand.Publish("   ", "text"));
    }

    [Fact]
    public void Publish_Should_Throw_When_Description_Blank()
    {
        Should.Throw<ArgumentException>(() => Demand.Publish("title", "   "));
    }

    [Fact]
    public void Close_Should_BeIdempotent()
    {
        Demand demand = Demand.Publish("title", "text");

        demand.Close();
        demand.Close();

        demand.IsOpen.ShouldBeFalse();
        demand.UpdatedAtUtc.ShouldNotBeNull();
    }

    [Fact]
    public void Reopen_Should_BeIdempotent()
    {
        Demand demand = Demand.Publish("title", "text");
        demand.Close();

        demand.Reopen();
        demand.Reopen();

        demand.IsOpen.ShouldBeTrue();
    }

    [Fact]
    public void Update_Should_ReplaceText_And_KeepVotingState()
    {
        Demand demand = Demand.Publish("title", "text");
        demand.Close();

        demand.Update("  new title  ", "  new text  ");

        demand.Title.ShouldBe("new title");
        demand.Description.ShouldBe("new text");
        demand.IsOpen.ShouldBeFalse();
        demand.UpdatedAtUtc.ShouldNotBeNull();
    }

    [Fact]
    public void Restore_Should_ClearSoftDeleteMarkers()
    {
        Demand demand = Demand.Publish("title", "text");
        typeof(Demand).GetProperty(nameof(Demand.IsDeleted))!
            .SetValue(demand, true);

        demand.Restore();

        demand.IsDeleted.ShouldBeFalse();
        demand.DeletedOnUtc.ShouldBeNull();
        demand.DeletedBy.ShouldBeNull();
    }
}
