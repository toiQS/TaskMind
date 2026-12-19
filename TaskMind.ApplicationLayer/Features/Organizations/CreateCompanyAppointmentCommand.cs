using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Education;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record CreateCompanyAppointmentCommand(Guid CompanyId, ScheduleEntryRequest Request)
    : IRequest<ServiceResult<ScheduleEntryResult>>;

public sealed class CreateCompanyAppointmentHandler
    : IRequestHandler<CreateCompanyAppointmentCommand, ServiceResult<ScheduleEntryResult>>
{
    public Task<ServiceResult<ScheduleEntryResult>> Handle(
        CreateCompanyAppointmentCommand command,
        CancellationToken cancellationToken)
    {
        var entry = new ScheduleEntryResult(
            Guid.NewGuid(),
            command.Request.Title,
            command.Request.StartsAt,
            command.Request.EndsAt,
            command.Request.Location,
            command.Request.Category);
        return Task.FromResult(ServiceResult<ScheduleEntryResult>.Success(entry, "Đã tạo lịch hẹn."));
    }
}
