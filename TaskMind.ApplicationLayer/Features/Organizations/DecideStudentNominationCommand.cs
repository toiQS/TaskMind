using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record DecideStudentNominationCommand(
    Guid CompanyId,
    Guid NominationId,
    DecideStudentNominationRequest Request)
    : IRequest<ServiceResult>;

public sealed partial class StudentNominationHandlers : IRequestHandler<DecideStudentNominationCommand, ServiceResult>
{
    public async Task<ServiceResult> Handle(DecideStudentNominationCommand command, CancellationToken ct)
    {
        if (!Enum.TryParse<StudentNominationStatus>(command.Request.Status, true, out var status) ||
            !Enum.IsDefined(status))
            return ServiceResult.Failure("Trạng thái xử lý đề cử không hợp lệ.");
        var actor = await CurrentAccount(ct);
        if (actor is not AdminCompany admin || admin.CompanyId != command.CompanyId)
            return ServiceResult.Forbidden();
        if (!await _db.Companies.AnyAsync(item =>
                item.Id == command.CompanyId &&
                item.IsVerified && item.Status == EntityStatus.Active, ct))
            return ServiceResult.Forbidden();
        var nomination = await _db.StudentNominations.SingleOrDefaultAsync(item =>
            item.Id == command.NominationId &&
            item.TargetCompanyId == command.CompanyId, ct);
        if (nomination is null) return ServiceResult.NotFound("Không tìm thấy đề cử.");
        var result = nomination.Decide(status, command.Request.Reason);
        if (!result.IsSuccess) return ServiceResult.Failure(result.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success(status == StudentNominationStatus.InterviewInvited
            ? "Đã mời học viên phỏng vấn."
            : "Đã từ chối đề cử.");
    }
}
