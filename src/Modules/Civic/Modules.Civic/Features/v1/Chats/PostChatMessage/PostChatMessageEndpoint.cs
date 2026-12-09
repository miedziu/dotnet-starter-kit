using FSH.Framework.Shared.Identity.Authorization;
using FSH.Modules.Civic.Contracts.Authorization;
using FSH.Modules.Civic.Contracts.v1.Chats;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Chats.PostChatMessage;

/// <summary>Body for posting a chat message.</summary>
public sealed record PostChatMessageRequest(string Text);

/// <summary>Posts a message to a room the caller may write to.</summary>
public static class SendChatMessageEndpoint
{
    internal static RouteHandlerBuilder MapSendChatMessageEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPost("/chat/{kind}/{id}/messages",
                async (string kind, string id, PostChatMessageRequest request, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(new PostChatMessageCommand(kind, id, request.Text), ct)))
            .WithName("PostChatMessage")
            .WithSummary("Post in a unit chat room")
            .RequirePermission(CivicPermissions.Chats.Post);
    }
}
