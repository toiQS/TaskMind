using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Represents a query that retrieves an exchange contract.</summary>
public sealed record GetExchangeContractQuery(Guid ContractId)
    : IRequest<ServiceResult<ExchangeContractDto>>;
