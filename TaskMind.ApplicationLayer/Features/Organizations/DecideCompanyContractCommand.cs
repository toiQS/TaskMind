using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Companies;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record DecideCompanyContractCommand(Guid CompanyId, Guid ContractId, string Decision)
    : IRequest<ServiceResult<ContractResult>>;

public sealed class DecideCompanyContractHandler
    : IRequestHandler<DecideCompanyContractCommand, ServiceResult<ContractResult>>
{
    public Task<ServiceResult<ContractResult>> Handle(
        DecideCompanyContractCommand command,
        CancellationToken cancellationToken)
    {
        var status = command.Decision.Trim().ToLowerInvariant() switch
        {
            "accept" or "active" => "Active",
            "complete" or "completed" => "Completed",
            "dispute" or "disputed" => "Disputed",
            "cancel" or "cancelled" => "Cancelled",
            _ => "Negotiating"
        };
        var contract = new ContractResult(command.ContractId, "Hợp đồng công ty", status, null, null, null);
        return Task.FromResult(ServiceResult<ContractResult>.Success(contract, "Đã cập nhật trạng thái hợp đồng."));
    }
}
