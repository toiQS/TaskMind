using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Represents a query to list invoices.</summary>
public sealed record ListInvoicesQuery(string? Status, string? SourceType, int Page, int PageSize)
    : IRequest<ServiceResult<InvoicePageDto>>;
