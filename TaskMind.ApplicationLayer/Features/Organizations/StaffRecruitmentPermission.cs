using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record SetStaffRecruitmentPermissionCommand(
    Guid CompanyId, Guid StaffId, bool CanManageRecruitment) : IRequest<ServiceResult>;

public sealed class SetStaffRecruitmentPermissionHandler
    : IRequestHandler<SetStaffRecruitmentPermissionCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public SetStaffRecruitmentPermissionHandler(
        IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult> Handle(
        SetStaffRecruitmentPermissionCommand command, CancellationToken ct)
    {
        var actor = await OrganizationRules.GetCurrentAccount(_db, _session, ct);
        if (actor is not AdminCompany admin ||
            !admin.IsVerified ||
            admin.Status != EntityStatus.Active ||
            admin.CompanyId != command.CompanyId)
            return ServiceResult.Forbidden("Chỉ Admin của công ty mới có thể quản lý quyền tuyển dụng.");

        if (!await _db.Companies.AnyAsync(company =>
                company.Id == command.CompanyId &&
                company.IsVerified &&
                company.Status == EntityStatus.Active, ct))
            return ServiceResult.Forbidden("Công ty không ở trạng thái hoạt động.");

        var staff = await _db.Staffs.SingleOrDefaultAsync(item =>
            item.Id == command.StaffId && item.CompanyId == command.CompanyId, ct);
        if (staff is null)
            return ServiceResult.NotFound("Không tìm thấy nhân sự của công ty.");
        if (command.CanManageRecruitment &&
            !await _db.Accounts.AnyAsync(account =>
                account.Id == staff.Id &&
                account.IsVerified &&
                account.Status == EntityStatus.Active, ct))
            return ServiceResult.Failure("Chỉ có thể cấp quyền cho tài khoản nhân sự đang hoạt động.");

        var changed = staff.SetRecruitmentPermission(command.CanManageRecruitment);
        if (!changed.IsSuccess)
            return ServiceResult.Failure(changed.Message);

        var audit = AuditLog.Record(
            actor.Id,
            command.CanManageRecruitment
                ? "StaffRecruitmentPermissionGranted"
                : "StaffRecruitmentPermissionRevoked",
            nameof(Staff),
            staff.Id);
        if (!audit.IsSuccess || audit.Data is null)
            return ServiceResult.Error(audit.Message);

        _db.AuditLogs.Add(audit.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success(command.CanManageRecruitment
            ? "Đã cấp quyền quản trị tuyển dụng."
            : "Đã thu hồi quyền quản trị tuyển dụng.");
    }
}

public sealed record RecruitmentAccessDto(Guid? CompanyId, bool CanManageRecruitment);

public sealed record GetRecruitmentAccessQuery : IRequest<ServiceResult<RecruitmentAccessDto>>;

public sealed class GetRecruitmentAccessHandler
    : IRequestHandler<GetRecruitmentAccessQuery, ServiceResult<RecruitmentAccessDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public GetRecruitmentAccessHandler(
        IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<RecruitmentAccessDto>> Handle(
        GetRecruitmentAccessQuery query, CancellationToken ct)
    {
        var account = await OrganizationRules.GetCurrentAccount(_db, _session, ct);
        if (account is not { IsVerified: true, Status: EntityStatus.Active })
            return ServiceResult<RecruitmentAccessDto>.Unauthorized(
                "Không xác định được tài khoản đang hoạt động.");

        if (account is AdminCompany admin &&
            await _db.Companies.AnyAsync(company =>
                company.Id == admin.CompanyId &&
                company.IsVerified &&
                company.Status == EntityStatus.Active, ct))
            return ServiceResult<RecruitmentAccessDto>.Success(
                new RecruitmentAccessDto(admin.CompanyId, true));

        if (account is Staff staff &&
            staff.IsActive &&
            await _db.Companies.AnyAsync(company =>
                company.Id == staff.CompanyId &&
                company.IsVerified &&
                company.Status == EntityStatus.Active, ct))
            return ServiceResult<RecruitmentAccessDto>.Success(
                new RecruitmentAccessDto(
                    staff.CompanyId,
                    staff.DepartmentRole == StaffDepartmentRole.HumanResources &&
                    staff.CanManageRecruitment));

        return ServiceResult<RecruitmentAccessDto>.Success(
            new RecruitmentAccessDto(null, false));
    }
}
