using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Education;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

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
        if (!await _db.Companies.AnyAsync(item =>
                item.Id == command.CompanyId &&
                item.IsVerified &&
                item.Status == EntityStatus.Active, cancellationToken))
            return ServiceResult<ScheduleEntryResult>.NotFound("Không tìm thấy công ty.");
        var scope = await CompanyAppointmentRules.GetScope(
            _db, _session, command.CompanyId, cancellationToken);
        if (scope is null)
            return ServiceResult<ScheduleEntryResult>.Forbidden();
        if (!Enum.TryParse<ScheduleEntryCategory>(command.Request.Category, true, out var category) ||
            !Enum.IsDefined(category) ||
            !scope.Categories.Contains(category))
            return ServiceResult<ScheduleEntryResult>.Failure("Loại lịch hẹn không hợp lệ.");

        var created = ScheduleEntry.Create(scope.ActorId, command.Request.Title,
            command.Request.StartsAt, command.Request.EndsAt, command.Request.Location,
            category, companyId: command.CompanyId, relatedEntityId: command.Request.RelatedEntityId);
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<ScheduleEntryResult>.Failure(created.Message);
        _db.ScheduleEntries.Add(created.Data);
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<ScheduleEntryResult>.Success(new ScheduleEntryResult(
            created.Data.Id, created.Data.Name, created.Data.StartsAtUtc, created.Data.EndsAtUtc,
            created.Data.Location, created.Data.Category.ToString(), created.Data.WorkflowStatus.ToString()),
            "Đã tạo lịch hẹn.");
    }
}
