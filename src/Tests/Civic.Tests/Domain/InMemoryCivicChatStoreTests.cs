using FSH.Modules.Civic.Features.v1.Chats;

namespace Civic.Tests.Domain;

public sealed class InMemoryCivicChatStoreTests
{
    private static readonly DateTimeOffset T0 = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Cooldown = TimeSpan.FromSeconds(5);

    private readonly InMemoryCivicChatStore _sut = new();

    private static ChatAppendResult Append(
        InMemoryCivicChatStore store,
        string room,
        string authorId,
        string authorName,
        int userIntId,
        string text,
        DateTimeOffset at) =>
        store.TryAppend(room, authorId, authorName, userIntId, text, at, Cooldown);

    [Fact]
    public void Keeps_Only_The_Last_Ten_Messages_In_Ephemeral_Rooms()
    {
        for (int i = 1; i <= 12; i++)
        {
            ChatAppendResult result = Append(
                _sut, "voivodeship:2", $"user-{i}", "Author", i, $"m{i}", T0.AddSeconds(i));
            result.Accepted.ShouldBeTrue();
        }

        var messages = _sut.GetMessages("voivodeship:2");

        messages.Count.ShouldBe(10);
        messages[0].Text.ShouldBe("m3");
        messages[^1].Text.ShouldBe("m12");
    }

    [Fact]
    public void Rejects_Second_Message_From_Same_Author_Within_Cooldown()
    {
        Append(_sut, "commune:201011", "a", "A", 1, "first", T0);

        ChatAppendResult second = Append(
            _sut, "commune:201011", "a", "A", 1, "second", T0.AddSeconds(2));

        second.Accepted.ShouldBeFalse();
        second.RetryAfterSeconds.ShouldBe(3);
        second.Message.ShouldBeNull();
        _sut.GetMessages("commune:201011").Count.ShouldBe(1);
    }

    [Fact]
    public void Allows_Same_Author_After_Cooldown()
    {
        Append(_sut, "commune:201011", "a", "A", 1, "first", T0);

        ChatAppendResult second = Append(
            _sut, "commune:201011", "a", "A", 1, "second", T0.AddSeconds(5));

        second.Accepted.ShouldBeTrue();
        second.RetryAfterSeconds.ShouldBe(0);
    }

    [Fact]
    public void Another_Author_Resets_The_Cooldown()
    {
        Append(_sut, "commune:201011", "a", "A", 1, "first", T0);
        Append(_sut, "commune:201011", "b", "B", 2, "reply", T0.AddSeconds(1));

        ChatAppendResult second = Append(
            _sut, "commune:201011", "a", "A", 1, "again", T0.AddSeconds(2));

        second.Accepted.ShouldBeTrue();
        _sut.GetMessages("commune:201011").Count.ShouldBe(3);
    }

    [Fact]
    public void Rooms_Are_Isolated()
    {
        Append(_sut, "commune:201011", "a", "A", 1, "one", T0);
        Append(_sut, "commune:201012", "b", "B", 2, "two", T0.AddSeconds(1));

        _sut.GetMessages("commune:201011").Single().Text.ShouldBe("one");
        _sut.GetMessages("commune:201012").Single().Text.ShouldBe("two");
    }

    [Fact]
    public void Persisted_Rooms_Write_UnixCsv_And_Reload_After_Restart()
    {
        string directory = Directory.CreateTempSubdirectory("civic-chat-").FullName;
        try
        {
            var store = new InMemoryCivicChatStore(directory);
            Append(store, "commune:201011", "guid-a", "Ala", 7, "cześć, \"świecie\"", T0);
            Append(store, "district:201", "guid-b", "Bob", 8, "drugi", T0.AddSeconds(61));
            Append(store, "voivodeship:2", "guid-a", "Ala", 7, "ephemeral", T0.AddSeconds(120));

            string communePath = Path.Combine(directory, "0201011.csv");
            File.Exists(communePath).ShouldBeTrue();
            File.Exists(Path.Combine(directory, "0201.csv")).ShouldBeTrue();
            Directory.EnumerateFiles(directory).Count().ShouldBe(2);

            string[] lines = File.ReadAllLines(communePath);
            lines.ShouldHaveSingleItem();
            lines[0].ShouldStartWith(
                $"{T0.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture)},7,\"");

            var reloaded = new InMemoryCivicChatStore(directory);
            var communeMessages = reloaded.GetMessages("commune:201011");
            communeMessages.Single().Text.ShouldBe("cześć, \"świecie\"");
            communeMessages.Single().AuthorId.ShouldBe("7");
            communeMessages.Single().SentAtUtc.ShouldBe(T0);
            reloaded.GetMessages("district:201").Single().Text.ShouldBe("drugi");
            reloaded.GetMessages("voivodeship:2").ShouldBeEmpty();
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Persisted_City_Rooms_Use_A_City_Prefixed_File_And_Reload_After_Restart()
    {
        string directory = Directory.CreateTempSubdirectory("civic-chat-").FullName;
        try
        {
            var store = new InMemoryCivicChatStore(directory);
            Append(store, "city:809065", "guid-c", "Celina", 9, "witaj miasto", T0);

            string cityPath = Path.Combine(directory, "city-0809065.csv");
            File.Exists(cityPath).ShouldBeTrue();

            var reloaded = new InMemoryCivicChatStore(directory);
            var messages = reloaded.GetMessages("city:809065");
            messages.ShouldHaveSingleItem();
            messages[0].Text.ShouldBe("witaj miasto");
            messages[0].AuthorId.ShouldBe("9");
            messages[0].SentAtUtc.ShouldBe(T0);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
