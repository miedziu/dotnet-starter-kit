using System.Collections.Concurrent;
using FSH.Modules.Civic.Contracts.Dtos;

namespace FSH.Modules.Civic.Features.v1.Chats;

/// <summary>Outcome of a post attempt against the in-memory room.</summary>
public sealed record ChatAppendResult(bool Accepted, int RetryAfterSeconds, ChatMessageDto? Message);

/// <summary>
/// Unit chat storage. Deliberately in memory only: messages are not persisted,
/// and each process keeps the last ten messages per room.
/// </summary>
public interface ICivicChatStore
{
    IReadOnlyList<ChatMessageDto> GetMessages(string roomKey);

    ChatAppendResult TryAppend(
        string roomKey,
        string authorId,
        string authorName,
        string text,
        DateTimeOffset now,
        TimeSpan cooldown);
}

public sealed class InMemoryCivicChatStore : ICivicChatStore
{
    private const int MaxMessagesPerRoom = 10;

    private readonly ConcurrentDictionary<string, Room> _rooms = new(StringComparer.Ordinal);

    public IReadOnlyList<ChatMessageDto> GetMessages(string roomKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(roomKey);

        if (!_rooms.TryGetValue(roomKey, out Room? room))
        {
            return [];
        }

        lock (room.Sync)
        {
            return [.. room.Messages];
        }
    }

    public ChatAppendResult TryAppend(
        string roomKey,
        string authorId,
        string authorName,
        string text,
        DateTimeOffset now,
        TimeSpan cooldown)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(roomKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(authorId);
        ArgumentException.ThrowIfNullOrWhiteSpace(authorName);
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        Room room = _rooms.GetOrAdd(roomKey, _ => new Room());

        lock (room.Sync)
        {
            if (room.Messages.Count > 0)
            {
                ChatMessageDto last = room.Messages[^1];
                if (string.Equals(last.AuthorId, authorId, StringComparison.Ordinal))
                {
                    TimeSpan elapsed = now - last.SentAtUtc;
                    if (elapsed < cooldown)
                    {
                        int retry = (int)Math.Ceiling((cooldown - elapsed).TotalSeconds);
                        return new ChatAppendResult(false, Math.Max(1, retry), null);
                    }
                }
            }

            var message = new ChatMessageDto(
                Guid.NewGuid().ToString("N"),
                roomKey,
                authorId,
                authorName,
                text,
                now);

            room.Messages.Add(message);
            if (room.Messages.Count > MaxMessagesPerRoom)
            {
                room.Messages.RemoveAt(0);
            }

            return new ChatAppendResult(true, 0, message);
        }
    }

    private sealed class Room
    {
        public object Sync { get; } = new();

        public List<ChatMessageDto> Messages { get; } = [];
    }
}
