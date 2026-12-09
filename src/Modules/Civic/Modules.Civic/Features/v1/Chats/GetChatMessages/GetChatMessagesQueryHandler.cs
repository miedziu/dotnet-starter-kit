using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Chats;
using Mediator;

namespace FSH.Modules.Civic.Features.v1.Chats.GetChatMessages;

public sealed class GetChatMessagesQueryHandler(
    CivicChatRoomResolver resolver,
    ICivicChatStore store)
    : IQueryHandler<GetChatMessagesQuery, ChatMessagesDto>
{
    public async ValueTask<ChatMessagesDto> Handle(
        GetChatMessagesQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        ChatRoomContext room = await resolver
            .ResolveAsync(query.Kind, query.Id, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Chat room {query.Kind}/{query.Id} was not found.");

        IReadOnlyList<ChatMessageDto> messages = store.GetMessages(room.Key);

        return new ChatMessagesDto(
            room.Key,
            room.Kind,
            room.Id,
            room.Name,
            room.CanPost,
            messages);
    }
}
