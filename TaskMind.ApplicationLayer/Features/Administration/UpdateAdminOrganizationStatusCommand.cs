using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Organizations;
using TaskMind.ApplicationLayer.Models.Admin;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Administration;

public sealed record UpdateAdminOrganizationStatusCommand(
    Guid OrganizationId,
    OrganizationStatusRequest Request) : IRequest<ServiceResult<OrganizationManagementResult>>;

public sealed class UpdateAdminOrganizationStatusHandler
    : IRequestHandler<UpdateAdminOrganizationStatusCommand, ServiceResult<OrganizationManagementResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public UpdateAdminOrganizationStatusHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<OrganizationManagementResult>> Handle(
        UpdateAdminOrganizationStatusCommand command, CancellationToken ct)
    {
        var admin = await OrganizationRules.GetSystemAdmin(_db, _session, ct);
        if (admin is null) return ServiceResult<OrganizationManagementResult>.Forbidden();
        if (command.Request is null || string.IsNullOrWhiteSpace(command.Request.Reason) ||
            command.Request.Reason.Trim().Length > 500)
            return ServiceResult<OrganizationManagementResult>.Failure("Lý do quản trị là bắt buộc và không được vượt quá 500 ký tự.");
        if (!string.Equals(command.Request.Status, "Active", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(command.Request.Status, "Blocked", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(command.Request.Status, "Suspended", StringComparison.OrdinalIgnoreCase))
            return ServiceResult<OrganizationManagementResult>.Failure("Status chỉ nhận Active hoặc Blocked.");

        var company = await _db.Companies.SingleOrDefaultAsync(item => item.Id == command.OrganizationId, ct);
        var school = await _db.Schools.SingleOrDefaultAsync(item => item.Id == command.OrganizationId, ct);
        if (company is not null && school is not null)
            return ServiceResult<OrganizationManagementResult>.Failure("Mã tổ chức không xác định duy nhất loại hình.");
        if (company is null && school is null)
            return ServiceResult<OrganizationManagementResult>.NotFound("Không tìm thấy tổ chức.");

        var activate = string.Equals(command.Request.Status, "Active", StringComparison.OrdinalIgnoreCase);
        var result = company is not null
            ? activate ? company.Reactivate() : company.Suspend()
            : activate ? school!.Reactivate() : school!.Suspend();
        if (!result.IsSuccess)
            return ServiceResult<OrganizationManagementResult>.Failure(result.Message);

        var reason = new string(command.Request.Reason.Trim()
            .Where(character => !char.IsControl(character)).ToArray());
        var audit = AuditLog.Record(admin.Id,
            $"OrganizationStatus:{(activate ? "Active" : "Blocked")}: {reason}",
            company is not null ? "Company" : "School", command.OrganizationId);
        if (!audit.IsSuccess || audit.Data is null)
            return ServiceResult<OrganizationManagementResult>.Error(audit.Message);
        _db.AuditLogs.Add(audit.Data);
        await _db.SaveChangesAsync(ct);

        var organization = company is not null
            ? new OrganizationManagementResult(company.Id, company.CompanyName, "Company",
                company.Status.ToString(), new DateTimeOffset(DateTime.SpecifyKind(company.UpdateAt, DateTimeKind.Utc)))
            : new OrganizationManagementResult(school!.Id, school.SchoolName, "School",
                school.Status.ToString(), new DateTimeOffset(DateTime.SpecifyKind(school.UpdateAt, DateTimeKind.Utc)));
        return ServiceResult<OrganizationManagementResult>.Success(organization);
    }
}
