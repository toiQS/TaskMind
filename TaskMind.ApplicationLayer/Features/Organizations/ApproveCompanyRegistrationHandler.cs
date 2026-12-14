using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Handles the company registration approval workflow.</summary>
public sealed class ApproveCompanyRegistrationHandler
    : IRequestHandler<ApproveCompanyRegistrationCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ApproveCompanyRegistrationHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to approve a company registration.</summary>
    public async Task<ServiceResult> Handle(ApproveCompanyRegistrationCommand command, CancellationToken ct)
    {
        var actor = await OrganizationRules.GetSystemAdmin(_db, _session, ct);
        if (actor is null) return ServiceResult.Forbidden();
        var company = await _db.Companies.SingleOrDefaultAsync(item => item.Id == command.CompanyId, ct);
        if (company is null) return ServiceResult.NotFound("Không tìm thấy công ty.");
        var owner = await _db.Users.SingleOrDefaultAsync(item => item.Id == company.RequestedByUserId, ct);
        if (owner is null) return ServiceResult.Failure("Không tìm thấy người dùng đã đăng ký công ty.");
        if (await _db.AdminCompanies.AnyAsync(item => item.CompanyId == company.Id, ct))
            return ServiceResult.Failure("Công ty hoặc người đăng ký đã có tài khoản quản trị.");

        var verified = company.Verify();
        if (!verified.IsSuccess) return ServiceResult.Failure(verified.Message);
        var adminResult = AdminCompany.CreateAdminCompany(
            owner.Profile.CitizenId, owner.Profile.Email, owner.Security.PasswordHash, company.Id, owner.Id);
        if (!adminResult.IsSuccess || adminResult.Data is null)
            return ServiceResult.Failure(adminResult.Message);
        var adminVerified = adminResult.Data.Verify();
        if (!adminVerified.IsSuccess) return ServiceResult.Failure(adminVerified.Message);
        var records = OrganizationRules.AddOrganizationRecord(
            _db, actor.Id, owner.Id, company.Id, "Company", "RegistrationApproved",
            "Công ty đã được duyệt", $"Yêu cầu đăng ký {company.CompanyName} đã được duyệt. Bạn có thể đăng nhập bằng vai trò quản trị tổ chức.",
            NotificationType.Approval);
        if (!records.IsSuccess) return records;

        _db.AdminCompanies.Add(adminResult.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã duyệt công ty và cấp tài khoản quản trị.");
    }
}
