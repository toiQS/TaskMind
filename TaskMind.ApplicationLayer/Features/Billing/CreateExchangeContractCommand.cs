using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Represents a command to create an exchange contract.</summary>
public sealed record CreateExchangeContractCommand(Guid ProjectId, CreateExchangeContractRequest Request)
    : IRequest<ServiceResult<Guid>>;
