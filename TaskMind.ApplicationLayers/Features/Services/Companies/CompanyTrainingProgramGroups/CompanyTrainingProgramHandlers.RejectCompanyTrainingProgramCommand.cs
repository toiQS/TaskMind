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
        RejectCompanyTrainingProgramCommand command,
        CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<CompanyTrainingProgramResponse>.Unauthorized();
        var company = await LoadCompanyAsync(command.CompanyId, ct);
        if (company is null)
            return ServiceResult<CompanyTrainingProgramResponse>.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserApproveTraining(userId))
            return ServiceResult<CompanyTrainingProgramResponse>.Forbidden();
        var program = await LoadProgramAsync(command.CompanyId, command.ProgramId, ct);
        if (program is null)
            return ServiceResult<CompanyTrainingProgramResponse>.NotFound("Không tìm thấy chương trình đào tạo.");

        var rejected = CompanyTraining.RejectProgram(company, program, userId, command.Request.Reason);
        if (!rejected.IsSuccess)
            return ServiceResult<CompanyTrainingProgramResponse>.Failure(rejected.Message);
        await db.SaveChangesAsync(ct);
        return ServiceResult<CompanyTrainingProgramResponse>.Success(
            (await ToResponsesAsync([program], ct))[0], rejected.Message);
    }
}
