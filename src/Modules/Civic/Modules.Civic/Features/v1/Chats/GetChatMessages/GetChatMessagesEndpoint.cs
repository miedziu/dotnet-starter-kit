using FSH.Modules.Civic.Contracts.v1.Chats;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Chats.GetChatMessages;

/// <summary>Reads the last ten messages of a room. Public.</summary>
public static class GetChatMessagesEndpoint
{
    internal static RouteHandlerBuilder MapGetChatMessagesEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/chat/{kind}/{id}/messages",
                (string kind, string id, IMediator mediator, CancellationToken ct) =>
                    mediator.Send(new GetChatMessagesQuery(kind, id), ct))
            .WithName("GetChatMessages")
            .WithSummary("Read a unit chat room (public)")
            .AllowAnonymous();
    }
}
