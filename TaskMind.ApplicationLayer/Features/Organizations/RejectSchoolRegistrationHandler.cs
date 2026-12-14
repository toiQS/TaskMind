using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Handles the school registration rejection workflow.</summary>
public sealed class RejectSchoolRegistrationHandler
    : IRequestHandler<RejectSchoolRegistrationCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public RejectSchoolRegistrationHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to reject a school registration.</summary>
    public async Task<ServiceResult> Handle(RejectSchoolRegistrationCommand command, CancellationToken ct)
    {
        var actor = await OrganizationRules.GetSystemAdmin(_db, _session, ct);
        if (actor is null) return ServiceResult.Forbidden();
        var school = await _db.Schools.SingleOrDefaultAsync(item => item.Id == command.SchoolId, ct);
        if (school is null) return ServiceResult.NotFound("Không tìm thấy cơ sở đào tạo.");
        var rejected = school.RejectRegistration();
        if (!rejected.IsSuccess) return ServiceResult.Failure(rejected.Message);
        var message = $"Yêu cầu đăng ký {school.SchoolName} đã bị từ chối." +
                      (string.IsNullOrWhiteSpace(command.Reason) ? string.Empty : $" Lý do: {command.Reason.Trim()}");
        var records = OrganizationRules.AddOrganizationRecord(
            _db, actor.Id, school.RequestedByUserId, school.Id, "School", "RegistrationRejected",
            "Yêu cầu đăng ký cơ sở đào tạo bị từ chối", message, NotificationType.Warning);
        if (!records.IsSuccess) return records;
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã từ chối yêu cầu đăng ký cơ sở đào tạo.");
    }
}
