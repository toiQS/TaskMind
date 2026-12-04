using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Billing;

public sealed record CreateExchangeContractCommand(Guid ProjectId, CreateExchangeContractRequest Request)
    : IRequest<ServiceResult<Guid>>;
