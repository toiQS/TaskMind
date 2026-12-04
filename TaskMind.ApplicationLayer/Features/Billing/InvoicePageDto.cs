namespace TaskMind.ApplicationLayer.Features.Billing;

public sealed record InvoicePageDto(
    IReadOnlyCollection<InvoiceDto> Items, int Page, int PageSize, int TotalCount);
