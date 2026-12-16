using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Represents a command to apply an action to an exchange contract.</summary>
public sealed record ExchangeContractActionCommand(
    Guid ContractId, ExchangeContractAction Action, string? Reason) : IRequest<ServiceResult>;
