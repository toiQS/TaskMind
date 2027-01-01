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

public sealed partial class CompanyTrainingProgramHandlers
{
    public async Task<ServiceResult<CompanyTrainingProgramResponse>> Handle(
        GetCompanyTrainingProgramQuery query,
        CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<CompanyTrainingProgramResponse>.Unauthorized();
        var company = await LoadCompanyAsync(query.CompanyId, ct);
        if (company is null)
            return ServiceResult<CompanyTrainingProgramResponse>.NotFound("Không tìm thấy công ty.");
        if (!company.IsActiveMember(userId))
            return ServiceResult<CompanyTrainingProgramResponse>.Forbidden();

        var program = await LoadProgramAsync(query.CompanyId, query.ProgramId, ct);
        if (program is null)
            return ServiceResult<CompanyTrainingProgramResponse>.NotFound("Không tìm thấy chương trình đào tạo.");
        return ServiceResult<CompanyTrainingProgramResponse>.Success(
            (await ToResponsesAsync([program], ct))[0]);
    }
}
