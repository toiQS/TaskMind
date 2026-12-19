using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed partial class CompanyTrainingProgramHandlers
{
    public async Task<ServiceResult<CompanyTrainingProgramResponse>> Handle(
        SubmitCompanyTrainingProgramCommand command, CancellationToken ct)
    {
        var trainer = await GetActiveTrainer(command.CompanyId, ct);
        if (trainer is null)
            return ServiceResult<CompanyTrainingProgramResponse>.Forbidden(
                "Chỉ nhân sự đào tạo đang hoạt động của công ty mới có thể gửi chương trình.");
        if (!await IsActiveCompany(command.CompanyId, ct))
            return ServiceResult<CompanyTrainingProgramResponse>.Forbidden(
                "Công ty không ở trạng thái hoạt động.");

        var projectIds = command.Request.Tasks.Select(task => task.ProjectId).Distinct().ToArray();
        var projects = await _db.Projects
            .Where(item => projectIds.Contains(item.Id) && item.OwningEntityId == command.CompanyId)
            .ToDictionaryAsync(item => item.Id, ct);
        if (projects.Count != projectIds.Length)
            return ServiceResult<CompanyTrainingProgramResponse>.Failure(
                "Một hoặc nhiều dự án không thuộc công ty hoặc không tồn tại.");

        var inputs = command.Request.Tasks
            .Select(task => new CompanyTrainingTaskInput(projects[task.ProjectId], task.Requirement))
            .ToArray();
        var submitted = CompanyTrainingProgram.Submit(
            await _db.Companies.SingleAsync(item => item.Id == command.CompanyId, ct),
            trainer,
            command.Request.Title,
            command.Request.Topic,
            command.Request.Requirements,
            inputs);
        if (!submitted.IsSuccess || submitted.Data is null)
            return ServiceResult<CompanyTrainingProgramResponse>.Failure(submitted.Message);

        var audit = AuditLog.Record(
            trainer.Id, "CompanyTrainingProgramSubmitted",
            nameof(CompanyTrainingProgram), submitted.Data.Id);
        if (!audit.IsSuccess || audit.Data is null)
            return ServiceResult<CompanyTrainingProgramResponse>.Error(audit.Message);

        _db.CompanyTrainingPrograms.Add(submitted.Data);
        _db.AuditLogs.Add(audit.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<CompanyTrainingProgramResponse>.Success(ToResponse(submitted.Data));
    }
}
