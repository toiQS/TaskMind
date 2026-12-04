namespace TaskMind.ApplicationLayer.Features.Billing;

public sealed record InvoiceDto(
    Guid Id,
    string SourceType,
    Guid SourceRefId,
    decimal Amount,
    string Currency,
    string Status,
    DateTime? PaidAtUtc,
    DateTimeOffset CreatedAtUtc);
