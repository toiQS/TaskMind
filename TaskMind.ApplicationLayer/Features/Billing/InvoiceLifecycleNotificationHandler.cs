using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;
using TaskMind.DomainLayer.TaskMind.Domain.Events;

namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Handles invoice lifecycle notification workflows.</summary>
public sealed class InvoiceLifecycleNotificationHandler :
    INotificationHandler<InvoiceIssuedEvent>,
    INotificationHandler<InvoicePaidEvent>,
    INotificationHandler<InvoiceOverdueEvent>
{
    private readonly IApplicationDbContext _db;
    private readonly ILogger<InvoiceLifecycleNotificationHandler> _logger;
    public InvoiceLifecycleNotificationHandler(
        IApplicationDbContext db, ILogger<InvoiceLifecycleNotificationHandler> logger)
    {
        _db = db;
        _logger = logger;
    }

    /// <summary>Processes the invoice issued event event.</summary>
    public Task Handle(InvoiceIssuedEvent notification, CancellationToken cancellationToken) =>
        NotifyAsync(notification.InvoiceId, "Hoá đơn đã phát hành", cancellationToken);

    /// <summary>Processes the invoice paid event event.</summary>
    public Task Handle(InvoicePaidEvent notification, CancellationToken cancellationToken) =>
        NotifyAsync(notification.InvoiceId, "Hoá đơn đã thanh toán", cancellationToken);

    /// <summary>Processes the invoice overdue event event.</summary>
    public Task Handle(InvoiceOverdueEvent notification, CancellationToken cancellationToken) =>
        NotifyAsync(notification.InvoiceId, "Hoá đơn đã quá hạn", cancellationToken);

    private async Task NotifyAsync(Guid invoiceId, string title, CancellationToken ct)
    {
        var invoice = await _db.Invoices.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == invoiceId, ct);
        if (invoice is null)
        {
            _logger.LogError("Invoice {InvoiceId} was not found for its lifecycle notification", invoiceId);
            return;
        }

        Guid[] recipients;
        switch (invoice.SourceType)
        {
            case InvoiceSourceType.ExchangeFee:
                var parties = await _db.ExchangeContracts.AsNoTracking()
                    .Where(item => item.Id == invoice.SourceRefId)
                    .Select(item => new { item.PartyAAccountId, item.PartyBAccountId })
                    .SingleOrDefaultAsync(ct);
                recipients = parties is null
                    ? Array.Empty<Guid>()
                    : new[] { parties.PartyAAccountId, parties.PartyBAccountId }.Distinct().ToArray();
                break;
            case InvoiceSourceType.CompanySubscription:
                recipients = await _db.AdminCompanies.AsNoTracking()
                    .Where(item => item.CompanyId == invoice.SourceRefId)
                    .Select(item => item.Id).ToArrayAsync(ct);
                break;
            case InvoiceSourceType.SchoolSubscription:
                recipients = await _db.AdminSchools.AsNoTracking()
                    .Where(item => item.SchoolId == invoice.SourceRefId)
                    .Select(item => item.Id).ToArrayAsync(ct);
                break;
            default:
                recipients = Array.Empty<Guid>();
                break;
        }
        if (recipients.Length == 0)
        {
            _logger.LogWarning(
                "No recipients found for invoice {InvoiceId} with source {SourceType}/{SourceRefId}",
                invoice.Id, invoice.SourceType, invoice.SourceRefId);
            return;
        }

        var message = $"Hoá đơn {invoice.Id} ({invoice.Amount.Amount:0.00} {invoice.Amount.Currency}) " +
                      $"đã chuyển sang trạng thái {invoice.InvoiceStatus}.";
        foreach (var recipientId in recipients)
        {
            var result = Notification.Create(
                recipientId,
                title,
                message,
                invoice.InvoiceStatus == InvoiceStatus.Overdue
                    ? NotificationType.Warning
                    : NotificationType.System);
            if (!result.IsSuccess || result.Data is null)
                throw new InvalidOperationException(
                    $"Could not create invoice notification for {recipientId}: {result.Message}");
            _db.Notifications.Add(result.Data);
        }
    }
}
