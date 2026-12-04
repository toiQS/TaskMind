using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Billing;

public sealed record ListMyInvoicesQuery(string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<InvoicePageDto>>;
