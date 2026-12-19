using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Education;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record CreateCompanyAppointmentCommand(Guid CompanyId, ScheduleEntryRequest Request)
    : IRequest<ServiceResult<ScheduleEntryResult>>;

public sealed class CreateCompanyAppointmentHandler
    : IRequestHandler<CreateCompanyAppointmentCommand, ServiceResult<ScheduleEntryResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public CreateCompanyAppointmentHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<ScheduleEntryResult>> Handle(
        CreateCompanyAppointmentCommand command, CancellationToken cancellationToken)
    {
        var accountId = _session.GetUserId();
        if (!accountId.HasValue || accountId.Value == Guid.Empty)
            return ServiceResult<ScheduleEntryResult>.Unauthorized();
        if (!await _db.Companies.AnyAsync(item => item.Id == command.CompanyId, cancellationToken))
            return ServiceResult<ScheduleEntryResult>.NotFound("Không tìm thấy công ty.");
        if (!await _db.AdminCompanies.AnyAsync(
                item => item.Id == accountId.Value && item.CompanyId == command.CompanyId, cancellationToken) &&
            !await _db.Admins.AnyAsync(item => item.Id == accountId.Value, cancellationToken))
            return ServiceResult<ScheduleEntryResult>.Forbidden();
        if (!Enum.TryParse<ScheduleEntryCategory>(command.Request.Category, true, out var category) ||
            category is not (ScheduleEntryCategory.Appointment or ScheduleEntryCategory.Interview))
            return ServiceResult<ScheduleEntryResult>.Failure("Loại lịch hẹn không hợp lệ.");

        var created = ScheduleEntry.Create(accountId.Value, command.Request.Title,
            command.Request.StartsAt, command.Request.EndsAt, command.Request.Location,
            category, companyId: command.CompanyId, relatedEntityId: command.Request.RelatedEntityId);
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<ScheduleEntryResult>.Failure(created.Message);
        _db.ScheduleEntries.Add(created.Data);
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<ScheduleEntryResult>.Success(new ScheduleEntryResult(
            created.Data.Id, created.Data.Name, created.Data.StartsAtUtc, created.Data.EndsAtUtc,
            created.Data.Location, created.Data.Category.ToString()), "Đã tạo lịch hẹn.");
    }
}
