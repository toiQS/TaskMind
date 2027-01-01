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
        CreateCompanyContractCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ContractResult>.Unauthorized();
        var company = await LoadCompany(command.CompanyId, ct);
        if (company is null) return ServiceResult<ContractResult>.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserManageContracts(userId))
            return ServiceResult<ContractResult>.Forbidden("Chỉ chủ sở hữu công ty được đề xuất hợp đồng.");
        var partner = await db.Companies.SingleOrDefaultAsync(
            item => item.Id == command.Request.PartnerCompanyId && item.Status == EntityStatus.Active, ct);
        if (partner is null) return ServiceResult<ContractResult>.NotFound("Không tìm thấy công ty đối tác đang hoạt động.");

        var proposed = CompanyServiceAgreement.Propose(
            company.Id, partner.Id, userId, command.Request.Title, command.Request.Terms,
            command.Request.Amount, command.Request.StartsOn, command.Request.EndsOn);
        if (!proposed.IsSuccess || proposed.Data is null)
            return proposed.IsConflict
                ? ServiceResult<ContractResult>.Conflict(proposed.Message)
                : ServiceResult<ContractResult>.Failure(proposed.Message);

        db.CompanyServiceAgreements.Add(proposed.Data);
        await db.SaveChangesAsync(ct);
        return ServiceResult<ContractResult>.Success(ToContractResult(proposed.Data), "Đã gửi đề xuất hợp đồng.");
    }
}
