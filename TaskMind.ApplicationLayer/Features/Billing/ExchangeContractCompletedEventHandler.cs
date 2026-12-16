using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.ObjectValues;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;
using TaskMind.DomainLayer.TaskMind.Domain.Events;

namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Handles exchange contract completed event workflows.</summary>
public sealed class ExchangeContractCompletedEventHandler
    : INotificationHandler<ExchangeContractCompletedEvent>
{
    private readonly IApplicationDbContext _db;
    public ExchangeContractCompletedEventHandler(IApplicationDbContext db) => _db = db;

    /// <summary>Processes the exchange contract completed event event.</summary>
    public async Task Handle(ExchangeContractCompletedEvent notification, CancellationToken cancellationToken)
    {
        if (notification.ServiceFeeAmount == 0) return;
        if (await _db.Invoices.AnyAsync(item =>
                item.SourceType == InvoiceSourceType.ExchangeFee &&
                item.SourceRefId == notification.ExchangeContractId, cancellationToken))
            return;
        var created = Invoice.Create(
            InvoiceSourceType.ExchangeFee,
            notification.ExchangeContractId,
            Money.Of(notification.ServiceFeeAmount, notification.Currency));
        if (!created.IsSuccess || created.Data is null)
            throw new InvalidOperationException(
                $"Could not create exchange-fee invoice for contract {notification.ExchangeContractId}: {created.Message}");
        _db.Invoices.Add(created.Data);
    }
}
