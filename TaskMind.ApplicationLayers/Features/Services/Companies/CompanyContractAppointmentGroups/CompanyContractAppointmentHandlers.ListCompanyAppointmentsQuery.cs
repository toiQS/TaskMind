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
    public async Task<ServiceResult<PageResult<ScheduleEntryResult>>> Handle(
        ListCompanyAppointmentsQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<PageResult<ScheduleEntryResult>>.Unauthorized();
        var company = await LoadCompany(query.CompanyId, ct);
        if (company is null)
            return ServiceResult<PageResult<ScheduleEntryResult>>.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserManageAppointments(userId))
            return ServiceResult<PageResult<ScheduleEntryResult>>.Forbidden("Bạn không có quyền xem lịch công ty.");
        if (query.From is { } from && query.To is { } to && from > to)
            return ServiceResult<PageResult<ScheduleEntryResult>>.Failure("Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.");

        var source = db.CompanyAppointments.AsNoTracking()
            .Where(item => item.CompanyId == query.CompanyId);
        if (query.From is { } start)
            source = source.Where(item => item.StartsAtUtc >= start.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        if (query.To is { } end)
            source = source.Where(item => item.StartsAtUtc <= end.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc));

        var total = await source.CountAsync(ct);
        var rows = await source.OrderBy(item => item.StartsAtUtc).Take(100).ToListAsync(ct);
        return ServiceResult<PageResult<ScheduleEntryResult>>.Success(new(
            rows.Select(ToScheduleResult).ToArray(), 1, 100, total));
    }
}
