namespace FSH.Modules.Civic.Contracts.Dtos;

/// <summary>
/// One message in a unit chat room. Messages live in memory only - they are not
/// persisted - so the id is a per-process opaque value.
/// </summary>
public sealed record ChatMessageDto(
    string Id,
    string RoomKey,
    string AuthorId,
    string AuthorName,
    string Text,
    DateTimeOffset SentAtUtc);

/// <summary>The last messages of a room plus whether the caller may post.</summary>
public sealed record ChatMessagesDto(
    string RoomKey,
    string RoomKind,
    string RoomId,
    string RoomName,
    bool CanPost,
    IReadOnlyList<ChatMessageDto> Messages);

/// <summary>
/// Result of a post attempt. <see cref="RetryAfterSeconds"/> is 0 on success -
/// kept on the payload so the client can reset its countdown uniformly.
/// </summary>
public sealed record ChatPostResultDto(
    bool Accepted,
    int RetryAfterSeconds,
    ChatMessageDto? Message);
