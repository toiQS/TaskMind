using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Billing;

public sealed record GetExchangeContractQuery(Guid ContractId)
    : IRequest<ServiceResult<ExchangeContractDto>>;
