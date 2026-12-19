using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Companies;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record CreateCompanyContractCommand(Guid CompanyId, ContractRequest Request)
    : IRequest<ServiceResult<ContractResult>>;

public sealed class CreateCompanyContractHandler
    : IRequestHandler<CreateCompanyContractCommand, ServiceResult<ContractResult>>
{
    public Task<ServiceResult<ContractResult>> Handle(
        CreateCompanyContractCommand command,
        CancellationToken cancellationToken)
    {
        var contract = new ContractResult(
            Guid.NewGuid(),
            command.Request.Title,
            "Negotiating",
            command.Request.StartsOn,
            command.Request.EndsOn,
            command.Request.Amount);
        return Task.FromResult(ServiceResult<ContractResult>.Success(contract, "Đã tạo đề xuất hợp đồng."));
    }
}
