using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed partial class CompanyTrainingProgramHandlers
{
    public async Task<ServiceResult<CompanyTrainingProgramResponse>> Handle(
        ApproveCompanyTrainingProgramCommand command, CancellationToken ct)
    {
        var reviewer = await GetCompanyAdmin(command.CompanyId, ct);
        if (reviewer is null)
            return ServiceResult<CompanyTrainingProgramResponse>.Forbidden();

        var program = await LoadTrackedProgram(command.CompanyId, command.ProgramId, ct);
        if (program is null)
            return ServiceResult<CompanyTrainingProgramResponse>.NotFound(
                "Không tìm thấy chương trình đào tạo.");

        var maxSequence = await _db.CompanyTrainingPrograms
            .Where(item => item.CompanyId == command.CompanyId && item.SequenceNumber.HasValue)
            .MaxAsync(item => (int?)item.SequenceNumber, ct) ?? 0;
        if (maxSequence == int.MaxValue)
            return ServiceResult<CompanyTrainingProgramResponse>.Conflict(
                "Không thể cấp thêm số thứ tự cho chương trình của công ty.");

        var approved = program.Approve(reviewer, maxSequence + 1, DateTimeOffset.UtcNow);
        if (!approved.IsSuccess)
            return ServiceResult<CompanyTrainingProgramResponse>.Failure(approved.Message);

        return await SaveDecision(
            program, reviewer.Id, "CompanyTrainingProgramApproved", ct);
    }

    public async Task<ServiceResult<CompanyTrainingProgramResponse>> Handle(
        RejectCompanyTrainingProgramCommand command, CancellationToken ct)
    {
        var reviewer = await GetCompanyAdmin(command.CompanyId, ct);
        if (reviewer is null)
            return ServiceResult<CompanyTrainingProgramResponse>.Forbidden();

        var program = await LoadTrackedProgram(command.CompanyId, command.ProgramId, ct);
        if (program is null)
            return ServiceResult<CompanyTrainingProgramResponse>.NotFound(
                "Không tìm thấy chương trình đào tạo.");

        var rejected = program.Reject(
            reviewer, command.Request.Reason, DateTimeOffset.UtcNow);
        if (!rejected.IsSuccess)
            return ServiceResult<CompanyTrainingProgramResponse>.Failure(rejected.Message);

        return await SaveDecision(
            program, reviewer.Id, "CompanyTrainingProgramRejected", ct);
    }
}
