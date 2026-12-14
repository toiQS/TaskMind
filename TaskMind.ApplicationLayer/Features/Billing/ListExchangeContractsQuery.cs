using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Represents a query to list exchange contracts.</summary>
public sealed record ListExchangeContractsQuery(Guid ProjectId, int Page, int PageSize)
    : IRequest<ServiceResult<ExchangeContractPageDto>>;
