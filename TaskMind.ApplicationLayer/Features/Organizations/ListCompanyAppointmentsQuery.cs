using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Education;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record ListCompanyAppointmentsQuery(Guid CompanyId, DateOnly? From, DateOnly? To)
    : IRequest<ServiceResult<PageResult<ScheduleEntryResult>>>;

public sealed class ListCompanyAppointmentsHandler
    : IRequestHandler<ListCompanyAppointmentsQuery, ServiceResult<PageResult<ScheduleEntryResult>>>
{
    public Task<ServiceResult<PageResult<ScheduleEntryResult>>> Handle(
        ListCompanyAppointmentsQuery query,
        CancellationToken cancellationToken)
    {
        var empty = Array.Empty<ScheduleEntryResult>();
        return Task.FromResult(ServiceResult<PageResult<ScheduleEntryResult>>.Success(
            new PageResult<ScheduleEntryResult>(empty, 1, 50, 0)));
    }
}
