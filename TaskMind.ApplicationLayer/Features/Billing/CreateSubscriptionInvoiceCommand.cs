using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Represents a command to create a subscription invoice.</summary>
public sealed record CreateSubscriptionInvoiceCommand(
    InvoiceSourceType SourceType, Guid OrganizationId, decimal Amount, string Currency)
    : IRequest<ServiceResult<InvoiceDto>>;
