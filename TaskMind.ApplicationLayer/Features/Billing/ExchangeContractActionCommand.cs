using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Billing;

public sealed record ExchangeContractActionCommand(
    Guid ContractId, ExchangeContractAction Action, string? Reason) : IRequest<ServiceResult>;
