namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Represents a paginated result containing invoice records.</summary>
public sealed record InvoicePageDto(
    IReadOnlyCollection<InvoiceDto> Items, int Page, int PageSize, int TotalCount);
