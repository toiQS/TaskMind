using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Represents a query to list my invoices.</summary>
public sealed record ListMyInvoicesQuery(string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<InvoicePageDto>>;
