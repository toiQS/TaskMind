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
        CreateCompanyAppointmentCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ScheduleEntryResult>.Unauthorized();
        var company = await LoadCompany(command.CompanyId, ct);
        if (company is null) return ServiceResult<ScheduleEntryResult>.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserManageAppointments(userId))
            return ServiceResult<ScheduleEntryResult>.Forbidden("Bạn không có quyền tạo lịch công ty.");

        var created = CompanyAppointment.Create(
            company.Id, userId, command.Request.Title, command.Request.StartsAt,
            command.Request.EndsAt, command.Request.Location, command.Request.Category,
            command.Request.RelatedEntityId, DateTimeOffset.UtcNow);
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<ScheduleEntryResult>.Failure(created.Message);

        db.CompanyAppointments.Add(created.Data);
        await db.SaveChangesAsync(ct);
        return ServiceResult<ScheduleEntryResult>.Success(ToScheduleResult(created.Data), "Đã tạo lịch công ty.");
    }
}
