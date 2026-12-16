namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Carries invoice data returned by application operations.</summary>
public sealed record InvoiceDto(
    Guid Id,
    string SourceType,
    Guid SourceRefId,
    decimal Amount,
    string Currency,
    string Status,
    DateTime? PaidAtUtc,
    DateTimeOffset CreatedAtUtc);
