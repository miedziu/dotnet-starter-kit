using FSH.Framework.Web.Idempotency;
using FSH.Modules.Civic.Contracts.v1.Proposals;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Proposals.CreateProposal;

/// <summary>Body for creating a proposal.</summary>
public sealed record CreateProposalRequest(
    string Title,
    string Description,
    string ScopeLevel,
    int ScopeId,
    string ProposalType = "Perpetual",
    DateTime? EndDateUtc = null);

/// <summary>Creates a proposal (Registered users: Pending unless Moderator; Admins: published, no author).</summary>
public static class CreateProposalEndpoint
{
    internal static RouteHandlerBuilder MapCreateProposalEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPost("/proposals",
                async (CreateProposalRequest request, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(
                        new CreateProposalCommand(
                            request.Title,
                            request.Description,
                            request.ScopeLevel,
                            request.ScopeId,
                            request.ProposalType,
                            request.EndDateUtc),
                        ct)))
            .WithName("CreateProposal")
            .WithSummary("Create a civic proposal")
            .RequireAuthorization()
            .WithIdempotency();
    }
}
