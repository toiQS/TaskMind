using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Billing;

internal static class InvoiceMapping
{
    /// <summary>Maps the source entity to its application response model.</summary>
    public static InvoiceDto ToDto(Invoice item) => new(
        item.Id,
        item.SourceType.ToString(),
        item.SourceRefId,
        item.Amount.Amount,
        item.Amount.Currency,
        item.InvoiceStatus.ToString(),
        item.PaidAtUtc,
        item.CreateAt);
}
