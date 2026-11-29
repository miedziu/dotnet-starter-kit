using System.Net;

using FSH.Framework.Core.Exceptions;
using FSH.Framework.Eventing.Abstractions;
using FSH.Modules.Billing.Contracts;
using FSH.Modules.Billing.Contracts.Events;
using FSH.Modules.Billing.Data;
using FSH.Modules.Billing.Domain;
using FSH.Modules.Billing.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FSH.Modules.Billing.Services;

public sealed class BillingService : IBillingService
{
    private readonly BillingDbContext _db;
    private readonly IOutboxWriter _outbox;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<BillingService> _logger;

    public BillingService(
        BillingDbContext db,
        IOutboxWriter outbox,
        TimeProvider timeProvider,
        ILogger<BillingService> logger)
    {
        _db = db;
        _outbox = outbox;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<Invoice?> GenerateInvoiceForPeriodAsync(
        int periodYear,
        int periodMonth,
        CancellationToken ct = default)
    {
        var existing = await _db.Invoices
            .FirstOrDefaultAsync(i => i.PeriodYear == periodYear && i.PeriodMonth == periodMonth
                && i.Purpose == InvoicePurpose.Usage, ct)
            .ConfigureAwait(false);
        if (existing is not null)
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("[Billing] usage invoice already exists for period {Year}-{Month:00}, skipping",
                    periodYear, periodMonth);
            }
            return existing;
        }

        var subscription = await _db.Subscriptions
            .FirstOrDefaultAsync(s => s.Status == SubscriptionStatus.Active, ct)
            .ConfigureAwait(false);
        if (subscription is null)
        {
            _logger.LogWarning("[Billing] no active subscription, skipping invoice");
            return null;
        }

        var plan = await _db.Plans.FirstOrDefaultAsync(p => p.Id == subscription.PlanId, ct).ConfigureAwait(false)
            ?? throw new NotFoundException($"Plan {subscription.PlanId} not found.")
                .Localized<BillingResources>("Billing.PlanNotFound", subscription.PlanId);


        var invoiceNumber = BuildUsageInvoiceNumber(periodYear, periodMonth);
        var invoice = Invoice.CreateDraft(invoiceNumber, periodYear, periodMonth, plan.Currency,
            InvoicePurpose.Usage, periodStartUtc: null, periodEndUtc: null);


        _db.Invoices.Add(invoice);
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("[Billing] generated draft invoice {InvoiceNumber} period {Year}-{Month:00} total={Total} {Currency}",
                invoice.InvoiceNumber, periodYear, periodMonth, invoice.SubtotalAmount.Amount, invoice.Currency);
        }
        return invoice;
    }

    public async Task<int> GenerateInvoicesAsync(
        int periodYear,
        int periodMonth,
        CancellationToken ct = default)
    {
        var existing = await _db.Invoices
            .AnyAsync(i => i.PeriodYear == periodYear && i.PeriodMonth == periodMonth
                && i.Purpose == InvoicePurpose.Usage, ct)
            .ConfigureAwait(false);
        if (existing) return 0;

        var inv = await GenerateInvoiceForPeriodAsync(periodYear, periodMonth, ct).ConfigureAwait(false);
        return inv is not null ? 1 : 0;
    }

    public async Task IssueInvoiceAsync(Guid invoiceId, DateTime? dueAtUtc, CancellationToken ct = default)
    {
        var invoice = await LoadInvoiceAsync(invoiceId, ct).ConfigureAwait(false);
        invoice.Issue(dueAtUtc);
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    public async Task<Wallet> GetOrCreateWalletAsync(string currency, CancellationToken ct = default)
    {
        var wallet = await _db.Wallets
            .Include(w => w.Transactions)
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);
        if (wallet is null)
        {
            wallet = Wallet.Create(currency);
            _db.Wallets.Add(wallet);
            await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
        return wallet;
    }

    public async Task<Invoice> CreateTopupInvoiceAsync(Guid topupRequestId, CancellationToken ct = default)
    {
        var request = await _db.TopupRequests
            .FirstOrDefaultAsync(r => r.Id == topupRequestId && r.Status == TopupRequestStatus.Pending, ct)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Top-up request {topupRequestId} not found or not pending.")
                .Localized<BillingResources>("Billing.TopupRequestNotFoundOrNotPending", topupRequestId);

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var invoiceNumber = BuildTopupInvoiceNumber(now, topupRequestId);

        var invoice = Invoice.CreateTopupDraft(
            invoiceNumber,
            now.Year,
            now.Month,
            request.Amount.Currency,
            request.Amount.Amount,
            $"WhatsApp wallet top-up ({request.Amount.Amount:0.##} {request.Amount.Currency})");

        invoice.Issue();
        _db.Invoices.Add(invoice);
        request.MarkInvoiced(invoice.Id, request.Note);

        await _db.SaveChangesAsync(ct).ConfigureAwait(false);

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("[Billing] issued top-up invoice {InvoiceNumber} amount={Amount} {Currency}",
                invoice.InvoiceNumber, invoice.SubtotalAmount.Amount, invoice.Currency);
        }

        await _outbox.AddAsync(new InvoiceIssuedIntegrationEvent(
            Id: Guid.NewGuid(),
            OccurredAt: now,
            CorrelationId: Guid.NewGuid().ToString(),
            Source: "Billing",
            InvoiceId: invoice.Id,
            InvoiceNumber: invoice.InvoiceNumber,
            Amount: invoice.SubtotalAmount.Amount,
            Currency: invoice.Currency,
            DueAtUtc: invoice.DueAtUtc,
            PeriodYear: invoice.PeriodYear,
            PeriodMonth: invoice.PeriodMonth), ct).ConfigureAwait(false);

        return invoice;
    }

    public async Task MarkInvoicePaidAsync(Guid invoiceId, CancellationToken ct = default)
    {
        var invoice = await LoadInvoiceAsync(invoiceId, ct).ConfigureAwait(false);
        invoice.MarkPaid();

        if (invoice.Purpose == InvoicePurpose.Topup)
        {
            var topupRequest = await _db.TopupRequests
                .FirstOrDefaultAsync(r => r.InvoiceId == invoice.Id, ct)
                .ConfigureAwait(false);

            if (topupRequest is { Status: TopupRequestStatus.Invoiced })
            {
                var wallet = await _db.Wallets
                    .FirstOrDefaultAsync(w => w.Id == topupRequest.InvoiceId, ct)
                    .ConfigureAwait(false);

                if (wallet is null)
                {
                    wallet = Wallet.Create(invoice.Currency);
                    _db.Wallets.Add(wallet);
                }
                else if (!string.Equals(wallet.Currency, invoice.Currency, StringComparison.Ordinal))
                {
                    throw new CustomException(
                        $"Cannot credit a {invoice.Currency} top-up to a {wallet.Currency} wallet.",
                        errors: null,
                        HttpStatusCode.Conflict)
                        .Localized<BillingResources>("Billing.WalletCurrencyMismatch", invoice.Currency, wallet.Currency);
                }

                wallet.Credit(
                    invoice.SubtotalAmount,
                    WalletTransactionKind.Topup,
                    "WhatsApp wallet top-up",
                    topupRequest.Id.ToString());

                topupRequest.MarkCompleted();
            }
        }

        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    public async Task VoidInvoiceAsync(Guid invoiceId, string? reason, CancellationToken ct = default)
    {
        var invoice = await LoadInvoiceAsync(invoiceId, ct).ConfigureAwait(false);
        invoice.Void(reason);
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    private async Task<Invoice> LoadInvoiceAsync(Guid invoiceId, CancellationToken ct)
    {
        return await _db.Invoices
            .FirstOrDefaultAsync(i => i.Id == invoiceId, ct)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Invoice {invoiceId} not found.")
                .Localized<BillingResources>("Billing.InvoiceNotFound", invoiceId);
    }

    public async Task<Invoice?> CreateSubscriptionInvoiceAsync(
        Guid planId,
        DateTime periodStartUtc,
        DateTime periodEndUtc,
        CancellationToken ct = default)
    {
        var plan = await _db.Plans.FirstOrDefaultAsync(p => p.Id == planId, ct).ConfigureAwait(false)
            ?? throw new NotFoundException($"Plan {planId} not found.")
                .Localized<BillingResources>("Billing.PlanNotFound", planId);

        var termPrice = plan.TermPrice;
        if (termPrice.Amount <= 0m)
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("[Billing] plan {PlanKey} term price is zero, no subscription invoice", plan.Key);
            }
            return null;
        }

        var periodStart = DateTime.SpecifyKind(periodStartUtc, DateTimeKind.Utc);
        var periodEnd = DateTime.SpecifyKind(periodEndUtc, DateTimeKind.Utc);
        var invoiceNumber = BuildSubscriptionInvoiceNumber(periodStart);

        var existing = await _db.Invoices
            .FirstOrDefaultAsync(i => i.InvoiceNumber == invoiceNumber, ct)
            .ConfigureAwait(false);
        if (existing is not null) return existing;

        var invoice = Invoice.CreateDraft(invoiceNumber, periodStart.Year, periodStart.Month,
            plan.Currency, InvoicePurpose.Subscription, periodStart, periodEnd);
        invoice.AddLineItem(
            InvoiceLineItemKind.BaseFee,
            $"{plan.Name} — {plan.Interval} subscription ({periodStart:yyyy-MM-dd} to {periodEnd:yyyy-MM-dd})",
            1m,
            termPrice.Amount);
        invoice.Issue();

        _db.Invoices.Add(invoice);
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("[Billing] issued subscription invoice {InvoiceNumber} total={Total} {Currency}",
                invoice.InvoiceNumber, invoice.SubtotalAmount.Amount, invoice.Currency);
        }

        // Notify (e.g. email) that a real bill was issued. Only fires for newly-created
        // invoices — the idempotent early-return above skips this on event redelivery.
        await _outbox.AddAsync(new InvoiceIssuedIntegrationEvent(
            Id: Guid.NewGuid(),
            OccurredAt: _timeProvider.GetUtcNow().UtcDateTime,
            CorrelationId: Guid.NewGuid().ToString(),
            Source: "Billing",
            InvoiceId: invoice.Id,
            InvoiceNumber: invoice.InvoiceNumber,
            Amount: invoice.SubtotalAmount.Amount,
            Currency: invoice.Currency,
            DueAtUtc: invoice.DueAtUtc,
            PeriodYear: invoice.PeriodYear,
            PeriodMonth: invoice.PeriodMonth), ct).ConfigureAwait(false);

        return invoice;
    }

    private static string BuildUsageInvoiceNumber(int periodYear, int periodMonth) =>
        $"USG-{periodYear}{periodMonth:00}-GLBL";

    private static string BuildSubscriptionInvoiceNumber(DateTime periodStartUtc) =>
        $"SUB-{periodStartUtc:yyyyMM}-GLBL";

    private static string BuildTopupInvoiceNumber(DateTime now, Guid topupRequestId)
    {
        var suffix = Convert.ToHexString(topupRequestId.ToByteArray(), 12, 4);
        return $"TOP-{now:yyyyMM}-GLBL-{suffix}";
    }
}