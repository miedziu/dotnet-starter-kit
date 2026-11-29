using FSH.Framework.Shared.Persistence;
using FSH.Modules.Billing.Contracts.Dtos;
using Mediator;

namespace FSH.Modules.Billing.Contracts.v1.Wallets;

/// <summary>
/// Operator query — lists top-up requests across all tenants with optional filters.
/// non-root callers are automatically scoped to their own tenant.
/// </summary>
public sealed record GetTopupRequestsQuery(
    TopupRequestStatus? Status = null,
    int PageNumber = 1,
    int PageSize = 20) : IQuery<PagedResponse<TopupRequestDto>>;