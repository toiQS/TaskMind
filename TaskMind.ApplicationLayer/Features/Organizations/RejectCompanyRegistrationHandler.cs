using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Handles the company registration rejection workflow.</summary>
public sealed class RejectCompanyRegistrationHandler
    : IRequestHandler<RejectCompanyRegistrationCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public RejectCompanyRegistrationHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to reject a company registration.</summary>
    public async Task<ServiceResult> Handle(RejectCompanyRegistrationCommand command, CancellationToken ct)
    {
        var actor = await OrganizationRules.GetSystemAdmin(_db, _session, ct);
        if (actor is null) return ServiceResult.Forbidden();
        var company = await _db.Companies.SingleOrDefaultAsync(item => item.Id == command.CompanyId, ct);
        if (company is null) return ServiceResult.NotFound("Không tìm thấy công ty.");
        var rejected = company.RejectRegistration();
        if (!rejected.IsSuccess) return ServiceResult.Failure(rejected.Message);
        var message = $"Yêu cầu đăng ký {company.CompanyName} đã bị từ chối." +
                      (string.IsNullOrWhiteSpace(command.Reason) ? string.Empty : $" Lý do: {command.Reason.Trim()}");
        var records = OrganizationRules.AddOrganizationRecord(
            _db, actor.Id, company.RequestedByUserId, company.Id, "Company", "RegistrationRejected",
            "Yêu cầu đăng ký công ty bị từ chối", message, NotificationType.Warning);
        if (!records.IsSuccess) return records;
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã từ chối yêu cầu đăng ký công ty.");
    }
}
