using System.Collections.Concurrent;
using System.Globalization;
using FSH.Modules.Civic.Contracts.Dtos;

namespace FSH.Modules.Civic.Features.v1.Chats;

/// <summary>Outcome of a post attempt against the chat store.</summary>
public sealed record ChatAppendResult(bool Accepted, int RetryAfterSeconds, ChatMessageDto? Message);

/// <summary>
/// Unit chat storage (ADR-0007). Voivodeship and electoral rooms are ephemeral:
/// a process-local ring of the last ten messages. District, commune and city
/// rooms persist to no-header CSV files named by kind and zero-padded TERYT/SIMC
/// code, one row per message as <c>unixSeconds,userIntId,"body"</c>, and reload
/// at startup. City files carry a <c>city-</c> prefix because SIMC and TERC
/// codes are both seven digits.
/// </summary>
public interface ICivicChatStore
{
    IReadOnlyList<ChatMessageDto> GetMessages(string roomKey);

    ChatAppendResult TryAppend(
        string roomKey,
        string authorId,
        string authorName,
        int userIntId,
        string text,
        DateTimeOffset now,
        TimeSpan cooldown);

    /// <summary>
    /// Erasure (ADR-0008): removes every message authored by the given user
    /// from memory and from the persisted CSV files. Idempotent.
    /// </summary>
    void RemoveUserMessages(int userIntId);
}

public sealed class InMemoryCivicChatStore : ICivicChatStore
{
    private const int MaxEphemeralMessagesPerRoom = 10;

    private const int PersistedReadLimit = 50;

    private readonly ConcurrentDictionary<string, Room> _rooms = new(StringComparer.Ordinal);

    private readonly string? _chatDirectory;

    /// <summary>Creates a store with no persistence (tests / ephemeral-only).</summary>
    public InMemoryCivicChatStore()
        : this(chatDirectory: null)
    {
    }

    /// <summary>Creates a store persisting district/commune/city rooms under <paramref name="chatDirectory"/>.</summary>
    public InMemoryCivicChatStore(string? chatDirectory)
    {
        _chatDirectory = chatDirectory;
        if (string.IsNullOrWhiteSpace(_chatDirectory))
        {
            return;
        }

        Directory.CreateDirectory(_chatDirectory);
        foreach (string path in Directory.EnumerateFiles(_chatDirectory, "*.csv"))
        {
            LoadPersistedRoom(path);
        }
    }

    public IReadOnlyList<ChatMessageDto> GetMessages(string roomKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(roomKey);

        string key = NormalizeRoomKey(roomKey);
        if (!_rooms.TryGetValue(key, out Room? room))
        {
            return [];
        }

        lock (room.Sync)
        {
            List<StoredMessage> messages = room.Persisted
                ? room.Messages.Skip(Math.Max(0, room.Messages.Count - PersistedReadLimit)).ToList()
                : room.Messages;
            return [.. messages.Select(m => m.Message)];
        }
    }

    public ChatAppendResult TryAppend(
        string roomKey,
        string authorId,
        string authorName,
        int userIntId,
        string text,
        DateTimeOffset now,
        TimeSpan cooldown)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(roomKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(authorId);
        ArgumentException.ThrowIfNullOrWhiteSpace(authorName);
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        string key = NormalizeRoomKey(roomKey);
        Room room = _rooms.GetOrAdd(key, static k => new Room(IsPersistedKind(KindOf(k))));

        lock (room.Sync)
        {
            if (room.Messages.Count > 0)
            {
                StoredMessage last = room.Messages[^1];
                bool sameAuthor = userIntId > 0
                    ? last.UserIntId == userIntId
                    : string.Equals(last.Message.AuthorId, authorId, StringComparison.Ordinal);
                if (sameAuthor)
                {
                    TimeSpan elapsed = now - last.Message.SentAtUtc;
                    if (elapsed < cooldown)
                    {
                        int retry = (int)Math.Ceiling((cooldown - elapsed).TotalSeconds);
                        return new ChatAppendResult(false, Math.Max(1, retry), null);
                    }
                }
            }

            var message = new ChatMessageDto(
                Guid.NewGuid().ToString("N"),
                key,
                authorId,
                authorName,
                text,
                now);

            if (room.Persisted && _chatDirectory is not null)
            {
                AppendCsvLine(key, userIntId, text, now);
            }

            room.Messages.Add(new StoredMessage(message, userIntId));
            if (!room.Persisted && room.Messages.Count > MaxEphemeralMessagesPerRoom)
            {
                room.Messages.RemoveAt(0);
            }

            return new ChatAppendResult(true, 0, message);
        }
    }

    public void RemoveUserMessages(int userIntId)
    {
        foreach (var room in _rooms.Values)
        {
            lock (room.Sync)
            {
                room.Messages.RemoveAll(m => m.UserIntId == userIntId);
            }
        }

        if (_chatDirectory is null)
        {
            return;
        }

        foreach (string path in Directory.EnumerateFiles(_chatDirectory, "*.csv"))
        {
            string[] kept = File.ReadLines(path)
                .Where(line => !(TryParseCsvLine(line, out _, out int authorIntId, out _) && authorIntId == userIntId))
                .ToArray();
            string tempPath = path + ".tmp";
            File.WriteAllLines(tempPath, kept);
            File.Move(tempPath, path, overwrite: true);
        }
    }

    private void LoadPersistedRoom(string path)
    {
        string fileName = Path.GetFileNameWithoutExtension(path);
        string kind;
        int code;
        if (fileName.StartsWith("city-", StringComparison.OrdinalIgnoreCase))
        {
            if (!int.TryParse(fileName[5..], NumberStyles.None, CultureInfo.InvariantCulture, out code))
            {
                return;
            }

            kind = "city";
        }
        else
        {
            if (!int.TryParse(fileName, NumberStyles.None, CultureInfo.InvariantCulture, out code))
            {
                return;
            }

            // District codes are at most 4 digits (woj*100+pow); commune codes are 7.
            kind = fileName.Length <= 4 ? "district" : "commune";
        }

        string key = $"{kind}:{code.ToString(CultureInfo.InvariantCulture)}";
        var room = new Room(persisted: true);

        foreach (string line in File.ReadLines(path))
        {
            if (TryParseCsvLine(line, out long unixSeconds, out int userIntId, out string body)
                && body.Length > 0)
            {
                var message = new ChatMessageDto(
                    Guid.NewGuid().ToString("N"),
                    key,
                    userIntId.ToString(CultureInfo.InvariantCulture),
                    "Użytkownik",
                    body,
                    DateTimeOffset.FromUnixTimeSeconds(unixSeconds));
                room.Messages.Add(new StoredMessage(message, userIntId));
            }
        }

        _rooms[key] = room;
    }

    private void AppendCsvLine(string roomKey, int userIntId, string text, DateTimeOffset now)
    {
        string path = Path.Combine(_chatDirectory!, $"{FileCodeFor(roomKey)}.csv");
        long unixSeconds = now.ToUnixTimeSeconds();
        string body = text.Replace("\"", "\"\"", StringComparison.Ordinal);
        string line = string.Create(
            CultureInfo.InvariantCulture,
            $"{unixSeconds},{userIntId},\"{body}\"\n");
        File.AppendAllText(path, line);
    }

    internal static bool TryParseCsvLine(
        string line,
        out long unixSeconds,
        out int userIntId,
        out string body)
    {
        unixSeconds = 0;
        userIntId = 0;
        body = string.Empty;
        if (string.IsNullOrWhiteSpace(line))
        {
            return false;
        }

        int firstComma = line.IndexOf(',', StringComparison.Ordinal);
        if (firstComma < 0)
        {
            return false;
        }

        int secondCommaFromFirst = line.AsSpan(firstComma + 1).IndexOf(',');
        int secondComma = secondCommaFromFirst < 0 ? -1 : firstComma + 1 + secondCommaFromFirst;
        if (secondComma < 0)
        {
            return false;
        }

        if (!long.TryParse(line.AsSpan(0, firstComma), NumberStyles.None, CultureInfo.InvariantCulture, out unixSeconds)
            || !int.TryParse(
                line.AsSpan(firstComma + 1, secondComma - firstComma - 1),
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out userIntId))
        {
            return false;
        }

        string rawBody = line[(secondComma + 1)..].Trim();
        if (rawBody.Length >= 2 && rawBody[0] == '"' && rawBody[^1] == '"')
        {
            rawBody = rawBody[1..^1].Replace("\"\"", "\"", StringComparison.Ordinal);
        }

        body = rawBody;
        return true;
    }

    private static string FileCodeFor(string roomKey)
    {
        string kind = KindOf(roomKey);
        string idPart = roomKey[(roomKey.IndexOf(':', StringComparison.Ordinal) + 1)..];
        int code = int.Parse(idPart, CultureInfo.InvariantCulture);
        return kind switch
        {
            "district" => code.ToString("D4", CultureInfo.InvariantCulture),
            "city" => $"city-{code.ToString("D7", CultureInfo.InvariantCulture)}",
            _ => code.ToString("D7", CultureInfo.InvariantCulture),
        };
    }

    private static string KindOf(string roomKey)
    {
        int separator = roomKey.IndexOf(':', StringComparison.Ordinal);
        return separator < 0 ? roomKey : roomKey[..separator];
    }

    private static bool IsPersistedKind(string kind) =>
        string.Equals(kind, "district", StringComparison.OrdinalIgnoreCase)
        || string.Equals(kind, "commune", StringComparison.OrdinalIgnoreCase)
        || string.Equals(kind, "city", StringComparison.OrdinalIgnoreCase);

    private static string NormalizeRoomKey(string roomKey) => roomKey.Trim();

    private sealed record StoredMessage(ChatMessageDto Message, int UserIntId);

    private sealed class Room(bool persisted)
    {
        public object Sync { get; } = new();

        public bool Persisted { get; } = persisted;

        public List<StoredMessage> Messages { get; } = [];
    }
}
