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
        SubmitCompanyTrainingProgramCommand command,
        CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<CompanyTrainingProgramResponse>.Unauthorized();
        var company = await LoadCompanyAsync(command.CompanyId, ct);
        if (company is null)
            return ServiceResult<CompanyTrainingProgramResponse>.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserTrain(userId))
            return ServiceResult<CompanyTrainingProgramResponse>.Forbidden();
        if (command.Request.Tasks is null)
            return ServiceResult<CompanyTrainingProgramResponse>.Failure("Danh sách nhiệm vụ là bắt buộc.");

        var requestedTasks = command.Request.Tasks
            .Select(task => (task.ProjectId, task.Requirement))
            .ToArray();
        var projectIds = requestedTasks.Select(task => task.ProjectId).Distinct().ToArray();
        var projectCount = await db.CompanyProjects.CountAsync(
            project => project.CompanyId == command.CompanyId && projectIds.Contains(project.Id), ct);
        if (projectCount != projectIds.Length)
            return ServiceResult<CompanyTrainingProgramResponse>.Failure(
                "Mọi nhiệm vụ phải tham chiếu đến dự án thuộc cùng công ty.");

        var created = CompanyTrainingProgram.Submit(
            command.CompanyId, userId, command.Request.Title, command.Request.Topic,
            command.Request.Requirements, requestedTasks);
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<CompanyTrainingProgramResponse>.Failure(created.Message);

        var newProgram = created.Data;
        db.CompanyTrainingPrograms.Add(newProgram);
        await db.SaveChangesAsync(ct);
        return ServiceResult<CompanyTrainingProgramResponse>.Success(
            (await ToResponsesAsync([newProgram], ct))[0], "Đã gửi chương trình đào tạo.");
    }
}
