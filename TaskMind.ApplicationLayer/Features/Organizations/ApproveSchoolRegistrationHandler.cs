using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Handles the school registration approval workflow.</summary>
public sealed class ApproveSchoolRegistrationHandler
    : IRequestHandler<ApproveSchoolRegistrationCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ApproveSchoolRegistrationHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to approve a school registration.</summary>
    public async Task<ServiceResult> Handle(ApproveSchoolRegistrationCommand command, CancellationToken ct)
    {
        var actor = await OrganizationRules.GetSystemAdmin(_db, _session, ct);
        if (actor is null) return ServiceResult.Forbidden();
        var school = await _db.Schools.SingleOrDefaultAsync(item => item.Id == command.SchoolId, ct);
        if (school is null) return ServiceResult.NotFound("Không tìm thấy cơ sở đào tạo.");
        var owner = await _db.Users.SingleOrDefaultAsync(item => item.Id == school.RequestedByUserId, ct);
        if (owner is null) return ServiceResult.Failure("Không tìm thấy người dùng đã đăng ký cơ sở đào tạo.");
        if (await _db.AdminSchools.AnyAsync(item => item.SchoolId == school.Id, ct))
            return ServiceResult.Failure("Cơ sở đào tạo hoặc người đăng ký đã có tài khoản quản trị.");

        var verified = school.Verify();
        if (!verified.IsSuccess) return ServiceResult.Failure(verified.Message);
        var adminResult = AdminSchool.CreateAdminSchool(
            owner.Profile.CitizenId, owner.Profile.Email, owner.Security.PasswordHash, school.Id, owner.Id);
        if (!adminResult.IsSuccess || adminResult.Data is null)
            return ServiceResult.Failure(adminResult.Message);
        var adminVerified = adminResult.Data.Verify();
        if (!adminVerified.IsSuccess) return ServiceResult.Failure(adminVerified.Message);
        var records = OrganizationRules.AddOrganizationRecord(
            _db, actor.Id, owner.Id, school.Id, "School", "RegistrationApproved",
            "Cơ sở đào tạo đã được duyệt", $"Yêu cầu đăng ký {school.SchoolName} đã được duyệt. Bạn có thể đăng nhập bằng vai trò quản trị tổ chức.",
            NotificationType.Approval);
        if (!records.IsSuccess) return records;

        _db.AdminSchools.Add(adminResult.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã duyệt cơ sở đào tạo và cấp tài khoản quản trị.");
    }
}
