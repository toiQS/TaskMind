using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Billing;

public sealed record SetInvoiceStatusCommand(Guid InvoiceId, InvoiceStatusAction Action, string? Reason)
    : IRequest<ServiceResult>;
