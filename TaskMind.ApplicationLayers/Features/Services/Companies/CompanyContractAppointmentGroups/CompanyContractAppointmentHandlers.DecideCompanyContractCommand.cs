using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Requests;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.CompanyGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Companies;

public sealed partial class CompanyContractAppointmentHandlers
{
    public async Task<ServiceResult<ContractResult>> Handle(
        DecideCompanyContractCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ContractResult>.Unauthorized();
        var company = await LoadCompany(command.CompanyId, ct);
        if (company is null) return ServiceResult<ContractResult>.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserManageContracts(userId))
            return ServiceResult<ContractResult>.Forbidden("Chỉ chủ sở hữu công ty được xử lý hợp đồng.");
        var agreement = await db.CompanyServiceAgreements.SingleOrDefaultAsync(
            item => item.Id == command.ContractId, ct);
        if (agreement is null) return ServiceResult<ContractResult>.NotFound("Không tìm thấy hợp đồng.");
        if (agreement.ProposingCompanyId != company.Id && agreement.PartnerCompanyId != company.Id)
            return ServiceResult<ContractResult>.Forbidden("Hợp đồng không thuộc công ty này.");

        var result = agreement.Decide(company.Id, command.Decision, command.Note);
        if (!result.IsSuccess)
            return result.IsConflict
                ? ServiceResult<ContractResult>.Conflict(result.Message)
                : ServiceResult<ContractResult>.Failure(result.Message);
        await db.SaveChangesAsync(ct);
        return ServiceResult<ContractResult>.Success(ToContractResult(agreement), result.Message);
    }
}
