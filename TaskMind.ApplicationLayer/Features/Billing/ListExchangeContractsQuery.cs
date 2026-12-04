using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Billing;

public sealed record ListExchangeContractsQuery(Guid ProjectId, int Page, int PageSize)
    : IRequest<ServiceResult<ExchangeContractPageDto>>;
