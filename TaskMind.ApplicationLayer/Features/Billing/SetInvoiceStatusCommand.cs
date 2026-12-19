using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Represents a command to change an invoice's status.</summary>
public sealed record SetInvoiceStatusCommand(Guid InvoiceId, InvoiceStatusAction Action, string? Reason)
    : IRequest<ServiceResult<InvoiceDto>>;
