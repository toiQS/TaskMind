using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Requests;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.CompanyGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Companies;

public sealed partial class CompanyContractAppointmentHandlers
{
    public async Task<ServiceResult<ScheduleEntryResult>> Handle(
        UpdateCompanyAppointmentStatusCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ScheduleEntryResult>.Unauthorized();
        var company = await LoadCompany(command.CompanyId, ct);
        if (company is null) return ServiceResult<ScheduleEntryResult>.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserManageAppointments(userId))
            return ServiceResult<ScheduleEntryResult>.Forbidden("Bạn không có quyền cập nhật lịch công ty.");
        var appointment = await db.CompanyAppointments.SingleOrDefaultAsync(
            item => item.Id == command.AppointmentId && item.CompanyId == company.Id, ct);
        if (appointment is null) return ServiceResult<ScheduleEntryResult>.NotFound("Không tìm thấy lịch hẹn.");

        var updated = appointment.UpdateStatus(command.Request.Status, DateTimeOffset.UtcNow);
        if (!updated.IsSuccess)
            return updated.IsConflict
                ? ServiceResult<ScheduleEntryResult>.Conflict(updated.Message)
                : ServiceResult<ScheduleEntryResult>.Failure(updated.Message);
        await db.SaveChangesAsync(ct);
        return ServiceResult<ScheduleEntryResult>.Success(ToScheduleResult(appointment), updated.Message);
    }
}
