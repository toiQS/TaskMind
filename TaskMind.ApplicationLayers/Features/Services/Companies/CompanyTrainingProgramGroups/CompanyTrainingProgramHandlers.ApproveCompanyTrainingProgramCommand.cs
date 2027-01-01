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
        ApproveCompanyTrainingProgramCommand command,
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
        if (program.Progress != CompanyTrainingProgramStatus.PendingApproval)
            return ServiceResult<CompanyTrainingProgramResponse>.Conflict("Chương trình không còn chờ duyệt.");

        var sequence = company.ReserveTrainingProgramSequence(userId);
        if (!sequence.IsSuccess)
            return ServiceResult<CompanyTrainingProgramResponse>.Forbidden(sequence.Message);
        var approved = CompanyTraining.ApproveProgram(company, program, userId, sequence.Data);
        if (!approved.IsSuccess)
            return ServiceResult<CompanyTrainingProgramResponse>.Failure(approved.Message);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult<CompanyTrainingProgramResponse>.Conflict(
                "Chương trình công ty vừa được cập nhật. Tải lại rồi thử lại.");
        }

        return ServiceResult<CompanyTrainingProgramResponse>.Success(
            (await ToResponsesAsync([program], ct))[0], approved.Message);
    }
}
