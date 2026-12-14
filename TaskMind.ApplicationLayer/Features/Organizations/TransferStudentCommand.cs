using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a command to transfer a student between schools.</summary>
public sealed record TransferStudentCommand(Guid SourceSchoolId, Guid StudentId, Guid TargetSchoolId)
    : IRequest<ServiceResult>;

/// <summary>Handles the student transfer workflow.</summary>
public sealed class TransferStudentHandler :
    IRequestHandler<TransferStudentCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public TransferStudentHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to transfer a student between schools.</summary>
    public async Task<ServiceResult> Handle(TransferStudentCommand command, CancellationToken ct)
    {
        var actor = await OrganizationRules.GetCurrentAccount(_db, _session, ct);
        if (actor is not AdminSchool admin || admin.SchoolId != command.SourceSchoolId ||
            !admin.IsVerified || admin.Status != EntityStatus.Active)
            return ServiceResult.Forbidden("Chỉ Admin của cơ sở đào tạo hiện tại mới có quyền chuyển học viên.");
        if (!await _db.Schools.AnyAsync(item => item.Id == command.SourceSchoolId &&
                item.IsVerified && item.Status == EntityStatus.Active, ct))
            return ServiceResult.Forbidden("Cơ sở đào tạo hiện tại không ở trạng thái hoạt động.");
        if (!await _db.Schools.AnyAsync(item => item.Id == command.TargetSchoolId &&
                item.IsVerified && item.Status == EntityStatus.Active, ct))
            return ServiceResult.NotFound("Không tìm thấy cơ sở đào tạo đích đang hoạt động.");
        var student = await _db.Students.SingleOrDefaultAsync(item =>
            item.Id == command.StudentId && item.SchoolId == command.SourceSchoolId, ct);
        if (student is null) return ServiceResult.NotFound("Không tìm thấy học viên tại cơ sở đào tạo hiện tại.");
        var transferred = student.TransferTo(command.TargetSchoolId);
        if (!transferred.IsSuccess) return ServiceResult.Failure(transferred.Message);
        var record = OrganizationRules.AddOrganizationRecord(
            _db, actor.Id, student.Id, student.Id, "Student", "StudentTransferred",
            "Học viên đã được chuyển cơ sở đào tạo.",
            "Hồ sơ học viên của bạn đã được chuyển sang cơ sở đào tạo mới.",
            NotificationType.System);
        if (!record.IsSuccess) return record;
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã chuyển học viên sang cơ sở đào tạo mới.");
    }
}
