using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Education;
using TaskMind.ApplicationLayer.Models.Organizations;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record UpdateCompanyAppointmentStatusCommand(
    Guid CompanyId,
    Guid AppointmentId,
    CompanyAppointmentStatusRequest Request) : IRequest<ServiceResult<ScheduleEntryResult>>;

public sealed class UpdateCompanyAppointmentStatusHandler
    : IRequestHandler<UpdateCompanyAppointmentStatusCommand, ServiceResult<ScheduleEntryResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public UpdateCompanyAppointmentStatusHandler(
        IApplicationDbContext db,
        ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<ScheduleEntryResult>> Handle(
        UpdateCompanyAppointmentStatusCommand command,
        CancellationToken ct)
    {
        var scope = await CompanyAppointmentRules.GetScope(
            _db, _session, command.CompanyId, ct);
        if (scope is null)
            return ServiceResult<ScheduleEntryResult>.Forbidden();

        if (!Enum.TryParse<ScheduleEntryStatus>(command.Request.Status, true, out var status) ||
            status is not (ScheduleEntryStatus.Completed or ScheduleEntryStatus.Cancelled) ||
            !string.Equals(
                Enum.GetName(status), command.Request.Status.Trim(), StringComparison.OrdinalIgnoreCase))
            return ServiceResult<ScheduleEntryResult>.Failure(
                "Trạng thái chỉ nhận Completed hoặc Cancelled.");

        var entry = await _db.ScheduleEntries.SingleOrDefaultAsync(item =>
            item.Id == command.AppointmentId && item.CompanyId == command.CompanyId, ct);
        if (entry is null)
            return ServiceResult<ScheduleEntryResult>.NotFound("Không tìm thấy lịch hẹn.");
        if (!scope.Categories.Contains(entry.Category))
            return ServiceResult<ScheduleEntryResult>.Forbidden();

        var changed = entry.SetStatus(status);
        if (!changed.IsSuccess)
            return ServiceResult<ScheduleEntryResult>.Failure(changed.Message);
        var audit = AuditLog.Record(scope.ActorId,
            status == ScheduleEntryStatus.Completed
                ? "CompanyAppointmentCompleted"
                : "CompanyAppointmentCancelled",
            nameof(TaskMind.DomainLayer.TaskMind.Domain.Entities.ScheduleEntry),
            entry.Id);
        if (!audit.IsSuccess || audit.Data is null)
            return ServiceResult<ScheduleEntryResult>.Error(audit.Message);

        _db.AuditLogs.Add(audit.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<ScheduleEntryResult>.Success(new ScheduleEntryResult(
            entry.Id, entry.Name, entry.StartsAtUtc, entry.EndsAtUtc,
            entry.Location, entry.Category.ToString(), entry.WorkflowStatus.ToString()),
            status == ScheduleEntryStatus.Completed
                ? "Đã hoàn tất lịch hẹn."
                : "Đã hủy lịch hẹn.");
    }
}
