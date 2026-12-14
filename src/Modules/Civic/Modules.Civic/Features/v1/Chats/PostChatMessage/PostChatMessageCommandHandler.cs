using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Chats;
using Mediator;
using Microsoft.AspNetCore.SignalR;

namespace FSH.Modules.Civic.Features.v1.Chats.PostChatMessage;

public sealed class PostChatMessageCommandHandler(
    CivicChatRoomResolver resolver,
    ICivicChatStore store,
    IHubContext<CivicChatHub> hub)
    : ICommandHandler<PostChatMessageCommand, ChatPostResultDto>
{
    private static readonly TimeSpan Cooldown = TimeSpan.FromSeconds(5);

    public async ValueTask<ChatPostResultDto> Handle(
        PostChatMessageCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        ChatRoomContext room = await resolver
            .ResolveAsync(command.Kind, command.Id, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Nie znaleziono pokoju czatu {command.Kind}/{command.Id}.");

        if (!room.CanPost)
        {
            throw new ForbiddenException("Możesz pisać wyłącznie na czacie własnej jednostki.");
        }

        ChatAppendResult result = store.TryAppend(
            room.Key,
            room.UserId.ToString(),
            room.AuthorName,
            room.UserIntId,
            command.Text.Trim(),
            DateTimeOffset.UtcNow,
            Cooldown);

        if (result.Accepted && result.Message is not null)
        {
            await hub.Clients
                .Group(room.Key)
                .SendAsync("ChatMessageReceived", result.Message, cancellationToken)
                .ConfigureAwait(false);
        }

        return new ChatPostResultDto(result.Accepted, result.RetryAfterSeconds, result.Message);
    }
}
