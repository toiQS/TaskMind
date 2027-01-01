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
    public async Task<ServiceResult<PageResult<ContractResult>>> Handle(
        ListCompanyContractsQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<PageResult<ContractResult>>.Unauthorized();
        var company = await LoadCompany(query.CompanyId, ct);
        if (company is null)
            return ServiceResult<PageResult<ContractResult>>.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserManageContracts(userId))
            return ServiceResult<PageResult<ContractResult>>.Forbidden("Chỉ chủ sở hữu công ty được xem hợp đồng.");

        var source = db.CompanyServiceAgreements.AsNoTracking()
            .Where(item => item.ProposingCompanyId == query.CompanyId ||
                           item.PartnerCompanyId == query.CompanyId);
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            if (!Enum.TryParse<CompanyAgreementStatus>(query.Status, true, out var status) ||
                !Enum.IsDefined(status))
                return ServiceResult<PageResult<ContractResult>>.Failure("Trạng thái hợp đồng không hợp lệ.");
            source = source.Where(item => item.Progress == status);
        }

        var (page, size) = Paging.Normalize(query.Page, query.PageSize);
        var total = await source.CountAsync(ct);
        var rows = await source.OrderByDescending(item => item.CreateAt)
            .Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return ServiceResult<PageResult<ContractResult>>.Success(new(
            rows.Select(ToContractResult).ToArray(), page, size, total));
    }
}
