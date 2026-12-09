using Microsoft.AspNetCore.SignalR;

namespace FSH.Modules.Civic.Features.v1.Chats;

/// <summary>
/// Anonymous-friendly realtime hub for unit chats. It only manages group
/// membership; messages are posted through the authenticated HTTP endpoint so
/// validators and the in-memory store stay authoritative.
/// </summary>
public sealed class CivicChatHub : Hub
{
    public Task JoinRoom(string roomKey) =>
        string.IsNullOrWhiteSpace(roomKey)
            ? Task.CompletedTask
            : Groups.AddToGroupAsync(Context.ConnectionId, roomKey, Context.ConnectionAborted);

    public Task LeaveRoom(string roomKey) =>
        string.IsNullOrWhiteSpace(roomKey)
            ? Task.CompletedTask
            : Groups.RemoveFromGroupAsync(Context.ConnectionId, roomKey, Context.ConnectionAborted);
}
