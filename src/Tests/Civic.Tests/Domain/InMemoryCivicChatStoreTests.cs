using FSH.Modules.Civic.Features.v1.Chats;

namespace Civic.Tests.Domain;

public sealed class InMemoryCivicChatStoreTests
{
    private static readonly DateTimeOffset T0 = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Cooldown = TimeSpan.FromSeconds(5);

    private readonly InMemoryCivicChatStore _sut = new();

    [Fact]
    public void Keeps_Only_The_Last_Ten_Messages()
    {
        for (int i = 1; i <= 12; i++)
        {
            ChatAppendResult result = _sut.TryAppend(
                "commune:1", $"user-{i}", "Author", $"m{i}", T0.AddSeconds(i), Cooldown);
            result.Accepted.ShouldBeTrue();
        }

        var messages = _sut.GetMessages("commune:1");

        messages.Count.ShouldBe(10);
        messages[0].Text.ShouldBe("m3");
        messages[^1].Text.ShouldBe("m12");
    }

    [Fact]
    public void Rejects_Second_Message_From_Same_Author_Within_Cooldown()
    {
        _sut.TryAppend("commune:1", "a", "A", "first", T0, Cooldown);

        ChatAppendResult second = _sut.TryAppend(
            "commune:1", "a", "A", "second", T0.AddSeconds(2), Cooldown);

        second.Accepted.ShouldBeFalse();
        second.RetryAfterSeconds.ShouldBe(3);
        second.Message.ShouldBeNull();
        _sut.GetMessages("commune:1").Count.ShouldBe(1);
    }

    [Fact]
    public void Allows_Same_Author_After_Cooldown()
    {
        _sut.TryAppend("commune:1", "a", "A", "first", T0, Cooldown);

        ChatAppendResult second = _sut.TryAppend(
            "commune:1", "a", "A", "second", T0.AddSeconds(5), Cooldown);

        second.Accepted.ShouldBeTrue();
        second.RetryAfterSeconds.ShouldBe(0);
    }

    [Fact]
    public void Another_Author_Resets_The_Cooldown()
    {
        _sut.TryAppend("commune:1", "a", "A", "first", T0, Cooldown);
        _sut.TryAppend("commune:1", "b", "B", "reply", T0.AddSeconds(1), Cooldown);

        ChatAppendResult second = _sut.TryAppend(
            "commune:1", "a", "A", "again", T0.AddSeconds(2), Cooldown);

        second.Accepted.ShouldBeTrue();
        _sut.GetMessages("commune:1").Count.ShouldBe(3);
    }

    [Fact]
    public void Rooms_Are_Isolated()
    {
        _sut.TryAppend("commune:1", "a", "A", "one", T0, Cooldown);
        _sut.TryAppend("commune:2", "b", "B", "two", T0.AddSeconds(1), Cooldown);

        _sut.GetMessages("commune:1").Single().Text.ShouldBe("one");
        _sut.GetMessages("commune:2").Single().Text.ShouldBe("two");
    }
}
