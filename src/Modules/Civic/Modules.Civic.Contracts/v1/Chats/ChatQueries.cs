using FSH.Modules.Civic.Contracts.Dtos;
using Mediator;

namespace FSH.Modules.Civic.Contracts.v1.Chats;

/// <summary>
/// Read the last messages of a unit chat room. Public.
/// </summary>
/// <param name="Kind">One of: voivodeship | district | commune | electoral.</param>
/// <param name="Id">TERC code, or the electoral district id.</param>
public sealed record GetChatMessagesQuery(string Kind, string Id) : IQuery<ChatMessagesDto>;

/// <summary>
/// Post a message to a unit chat room. Requires authentication and the
/// <c>Permissions.Civic.Chats.Post</c> permission.
/// </summary>
/// <param name="Kind">One of: voivodeship | district | commune | electoral.</param>
/// <param name="Id">TERC code, or the electoral district id.</param>
/// <param name="Text">Message body, at most 255 bytes of UTF-8.</param>
public sealed record PostChatMessageCommand(string Kind, string Id, string Text)
    : ICommand<ChatPostResultDto>;
