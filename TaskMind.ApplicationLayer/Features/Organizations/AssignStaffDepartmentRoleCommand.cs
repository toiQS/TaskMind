using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record AssignStaffDepartmentRoleCommand(
    Guid CompanyId, Guid StaffId, StaffDepartmentRole DepartmentRole) : IRequest<ServiceResult>;

public sealed class AssignStaffDepartmentRoleHandler
    : IRequestHandler<AssignStaffDepartmentRoleCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public AssignStaffDepartmentRoleHandler(
        IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult> Handle(
        AssignStaffDepartmentRoleCommand command, CancellationToken ct)
    {
        if (!Enum.IsDefined(command.DepartmentRole))
            return ServiceResult.Failure("Vai trò bộ phận không hợp lệ.");

        var actor = await OrganizationRules.GetCurrentAccount(_db, _session, ct);
        if (actor is not AdminCompany admin ||
            !admin.IsVerified ||
            admin.Status != EntityStatus.Active ||
            admin.CompanyId != command.CompanyId)
            return ServiceResult.Forbidden("Chỉ Admin của công ty mới có thể phân công bộ phận.");

        if (!await _db.Companies.AnyAsync(company =>
                company.Id == command.CompanyId &&
                company.IsVerified &&
                company.Status == EntityStatus.Active, ct))
            return ServiceResult.Forbidden("Công ty không ở trạng thái hoạt động.");

        var staff = await _db.Staffs.SingleOrDefaultAsync(item =>
            item.Id == command.StaffId && item.CompanyId == command.CompanyId, ct);
        if (staff is null)
            return ServiceResult.NotFound("Không tìm thấy nhân sự của công ty.");
        if (!staff.IsVerified || staff.Status != EntityStatus.Active)
            return ServiceResult.Failure("Chỉ có thể phân công nhân sự đang hoạt động.");

        var assigned = staff.AssignDepartmentRole(command.DepartmentRole);
        if (!assigned.IsSuccess)
            return ServiceResult.Failure(assigned.Message);

        var audit = AuditLog.Record(
            admin.Id,
            "StaffDepartmentRoleAssigned",
            nameof(Staff),
            staff.Id);
        if (!audit.IsSuccess || audit.Data is null)
            return ServiceResult.Error(audit.Message);

        _db.AuditLogs.Add(audit.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success(
            $"Đã phân công nhân sự vào bộ phận {command.DepartmentRole}.");
    }
}
