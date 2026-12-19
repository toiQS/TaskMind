using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Companies;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record ListCompanyContractsQuery(Guid CompanyId, string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<ContractResult>>>;

public sealed class ListCompanyContractsHandler
    : IRequestHandler<ListCompanyContractsQuery, ServiceResult<PageResult<ContractResult>>>
{
    public Task<ServiceResult<PageResult<ContractResult>>> Handle(
        ListCompanyContractsQuery query,
        CancellationToken cancellationToken)
    {
        var empty = Array.Empty<ContractResult>();
        return Task.FromResult(ServiceResult<PageResult<ContractResult>>.Success(
            new PageResult<ContractResult>(empty, query.Page, query.PageSize, 0)));
    }
}
