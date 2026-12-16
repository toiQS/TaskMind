using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Projects;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a command to deactivate a organization member.</summary>
public sealed record DeactivateOrganizationMemberCommand(
    Guid OrganizationId, Guid MemberId, string MemberType)
    : IRequest<ServiceResult>;

/// <summary>Handles the organization member deactivation workflow.</summary>
public sealed class DeactivateOrganizationMemberHandler :
    IRequestHandler<DeactivateOrganizationMemberCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public DeactivateOrganizationMemberHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to deactivate a organization member.</summary>
    public async Task<ServiceResult> Handle(DeactivateOrganizationMemberCommand command, CancellationToken ct)
    {
        var actor = await OrganizationRules.GetCurrentAccount(_db, _session, ct);
        if (actor is not { IsVerified: true, Status: EntityStatus.Active })
            return ServiceResult.Forbidden("Không xác định được tài khoản đang hoạt động.");

        if (command.MemberType == "Staff")
        {
            if (actor is not AdminCompany companyAdmin || companyAdmin.CompanyId != command.OrganizationId)
                return ServiceResult.Forbidden("Chỉ Admin công ty mới có quyền ngừng hoạt động nhân sự.");
            if (!await _db.Companies.AnyAsync(item => item.Id == command.OrganizationId &&
                    item.IsVerified && item.Status == EntityStatus.Active, ct))
                return ServiceResult.Forbidden("Công ty không ở trạng thái hoạt động.");
            var staff = await _db.Staffs.SingleOrDefaultAsync(item =>
                item.Id == command.MemberId && item.CompanyId == command.OrganizationId, ct);
            if (staff is null) return ServiceResult.NotFound("Không tìm thấy nhân sự của công ty.");
            var deactivated = staff.Deactivate();
            if (!deactivated.IsSuccess) return ServiceResult.Failure(deactivated.Message);
            var record = OrganizationRules.AddOrganizationRecord(
                _db, actor.Id, staff.Id, staff.Id, "Staff", "StaffDeactivated",
                "Tài khoản nhân sự đã ngừng hoạt động.",
                "Quản trị viên công ty đã ngừng hoạt động tài khoản của bạn.",
                NotificationType.Warning);
            if (!record.IsSuccess) return record;
        }
        else if (command.MemberType is "Teacher" or "Student")
        {
            if (actor is not AdminSchool schoolAdmin || schoolAdmin.SchoolId != command.OrganizationId)
                return ServiceResult.Forbidden("Chỉ Admin cơ sở đào tạo mới có quyền quản lý giảng viên/học viên.");
            if (!await _db.Schools.AnyAsync(item => item.Id == command.OrganizationId &&
                    item.IsVerified && item.Status == EntityStatus.Active, ct))
                return ServiceResult.Forbidden("Cơ sở đào tạo không ở trạng thái hoạt động.");
            if (command.MemberType == "Teacher")
            {
                var teacher = await _db.Teachers.SingleOrDefaultAsync(item =>
                    item.Id == command.MemberId && item.SchoolId == command.OrganizationId, ct);
                if (teacher is null) return ServiceResult.NotFound("Không tìm thấy giảng viên của cơ sở đào tạo.");
                var deactivated = teacher.Deactivate();
                if (!deactivated.IsSuccess) return ServiceResult.Failure(deactivated.Message);
                var record = OrganizationRules.AddOrganizationRecord(
                    _db, actor.Id, teacher.Id, teacher.Id, "Teacher", "TeacherDeactivated",
                    "Tài khoản giảng viên đã ngừng hoạt động.",
                    "Quản trị viên cơ sở đào tạo đã ngừng hoạt động tài khoản của bạn.",
                    NotificationType.Warning);
                if (!record.IsSuccess) return record;
            }
            else
            {
                var student = await _db.Students.SingleOrDefaultAsync(item =>
                    item.Id == command.MemberId && item.SchoolId == command.OrganizationId, ct);
                if (student is null) return ServiceResult.NotFound("Không tìm thấy học viên của cơ sở đào tạo.");
                var deactivated = student.Deactivate();
                if (!deactivated.IsSuccess) return ServiceResult.Failure(deactivated.Message);
                var record = OrganizationRules.AddOrganizationRecord(
                    _db, actor.Id, student.Id, student.Id, "Student", "StudentDeactivated",
                    "Tài khoản học viên đã ngừng hoạt động.",
                    "Quản trị viên cơ sở đào tạo đã ngừng hoạt động tài khoản của bạn.",
                    NotificationType.Warning);
                if (!record.IsSuccess) return record;
            }
        }
        else
        {
            return ServiceResult.Failure("Loại thành viên không hợp lệ.");
        }

        await ProjectResourceRules.RevokeAccountWorkspacesAsync(_db, command.MemberId, ct);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã ngừng hoạt động thành viên.");
    }
}
