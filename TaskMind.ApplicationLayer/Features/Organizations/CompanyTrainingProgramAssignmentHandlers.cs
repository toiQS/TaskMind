using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed partial class CompanyTrainingProgramHandlers
{
    public async Task<ServiceResult<CompanyTrainingProgramResponse>> Handle(
        AssignCompanyTrainingProgramCommand command, CancellationToken ct)
    {
        var trainer = await GetActiveTrainer(command.CompanyId, ct);
        if (trainer is null)
            return ServiceResult<CompanyTrainingProgramResponse>.Forbidden();

        var program = await LoadTrackedProgram(command.CompanyId, command.ProgramId, ct);
        if (program is null)
            return ServiceResult<CompanyTrainingProgramResponse>.NotFound(
                "Không tìm thấy chương trình đào tạo.");
        var newHire = await _db.Staffs.SingleOrDefaultAsync(item =>
            item.Id == command.Request.StaffId && item.CompanyId == command.CompanyId, ct);
        if (newHire is null)
            return ServiceResult<CompanyTrainingProgramResponse>.NotFound(
                "Không tìm thấy nhân sự được giao.");

        var assigned = program.AssignToNewHire(newHire, trainer, DateTimeOffset.UtcNow);
        if (!assigned.IsSuccess)
            return ServiceResult<CompanyTrainingProgramResponse>.Failure(assigned.Message);

        return await SaveDecision(
            program, trainer.Id, "CompanyTrainingProgramAssigned", ct);
    }

    public async Task<ServiceResult<CompanyTrainingProgramResponse>> Handle(
        UpdateCompanyTrainingTaskCommand command, CancellationToken ct)
    {
        var account = await OrganizationRules.GetCurrentAccount(_db, _session, ct);
        if (account is not Staff staff ||
            !staff.IsVerified ||
            staff.Status != EntityStatus.Active ||
            !staff.IsActive ||
            staff.CompanyId != command.CompanyId)
            return ServiceResult<CompanyTrainingProgramResponse>.Forbidden();

        var program = await LoadTrackedProgram(command.CompanyId, command.ProgramId, ct);
        if (program is null)
            return ServiceResult<CompanyTrainingProgramResponse>.NotFound(
                "Không tìm thấy chương trình đào tạo.");

        var changed = program.SetTaskCompletion(
            command.TaskId, staff.Id, command.Request.IsCompleted, DateTimeOffset.UtcNow);
        if (!changed.IsSuccess)
            return ServiceResult<CompanyTrainingProgramResponse>.Failure(changed.Message);

        return await SaveDecision(
            program, staff.Id, "CompanyTrainingTaskProgressUpdated", ct);
    }
}
