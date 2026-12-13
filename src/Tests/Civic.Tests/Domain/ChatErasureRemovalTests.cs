using FSH.Modules.Civic.Features.v1.Chats;

namespace Civic.Tests.Domain;

public sealed class ChatErasureRemovalTests
{
    [Fact]
    public void RemoveUserMessages_Removes_Memory_And_Csv_Lines_For_That_User()
    {
        // Arrange
        string directory = Directory.CreateTempSubdirectory("civic-chat-erasure-").FullName;
        try
        {
            var store = new InMemoryCivicChatStore(directory);
            var now = DateTimeOffset.UtcNow;
            store.TryAppend("district:201", authorId: "7", authorName: "Jan", userIntId: 7, text: "hej", now, TimeSpan.Zero);
            store.TryAppend("district:201", authorId: "8", authorName: "Anna", userIntId: 8, text: "czesc", now.AddMinutes(1), TimeSpan.Zero);

            // Act
            store.RemoveUserMessages(7);

            // Assert
            var messages = store.GetMessages("district:201");
            messages.Count.ShouldBe(1);
            messages[0].Text.ShouldBe("czesc");
            File.ReadAllText(Path.Combine(directory, "0201.csv")).ShouldNotContain(",7,");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
