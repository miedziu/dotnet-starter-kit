using System.Globalization;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Contracts.v1.Chats;
using FSH.Modules.Civic.Data;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Chats.GetChatMessages;

public sealed class GetChatMessagesQueryHandler(
    CivicChatRoomResolver resolver,
    ICivicChatStore store,
    CivicDbContext dbContext)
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
            ?? throw new NotFoundException($"Nie znaleziono pokoju czatu {query.Kind}/{query.Id}.");

        IReadOnlyList<ChatMessageDto> messages = store.GetMessages(room.Key);
        messages = await EnrichPersistedAuthorNamesAsync(messages, cancellationToken).ConfigureAwait(false);

        return new ChatMessagesDto(
            room.Key,
            room.Kind,
            room.Id,
            room.Name,
            room.CanPost,
            messages);
    }

    /// <summary>
    /// Messages reloaded from CSV files carry only the author's IntId (as a
    /// numeric AuthorId) and a placeholder name; resolve display names here.
    /// Live messages carry a Guid AuthorId and pass through untouched.
    /// </summary>
    private async Task<IReadOnlyList<ChatMessageDto>> EnrichPersistedAuthorNamesAsync(
        IReadOnlyList<ChatMessageDto> messages,
        CancellationToken cancellationToken)
    {
        var persistedAuthorIds = new List<int>();
        foreach (ChatMessageDto message in messages)
        {
            if (int.TryParse(
                    message.AuthorId,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out int authorIntId)
                && !persistedAuthorIds.Contains(authorIntId))
            {
                persistedAuthorIds.Add(authorIntId);
            }
        }
        if (persistedAuthorIds.Count == 0)
        {
            return messages;
        }

        Dictionary<int, string> names = await dbContext.UserProfiles
            .AsNoTracking()
            .Where(p => persistedAuthorIds.Contains(p.Id))
            .Select(p => new { p.Id, p.UserName, p.DisplayName })
            .ToDictionaryAsync(
                x => x.Id,
                x => x.DisplayName ?? x.UserName ?? "Użytkownik",
                cancellationToken)
            .ConfigureAwait(false);

        return
        [
            .. messages.Select(m => int.TryParse(m.AuthorId, NumberStyles.Integer, CultureInfo.InvariantCulture, out int authorIntId)
                && names.TryGetValue(authorIntId, out string? name)
                ? m with { AuthorName = name }
                : m),
        ];
    }
}
