using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Education;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record ListCompanyAppointmentsQuery(Guid CompanyId, DateOnly? From, DateOnly? To)
    : IRequest<ServiceResult<PageResult<ScheduleEntryResult>>>;

public sealed class ListCompanyAppointmentsHandler
    : IRequestHandler<ListCompanyAppointmentsQuery, ServiceResult<PageResult<ScheduleEntryResult>>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ListCompanyAppointmentsHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<PageResult<ScheduleEntryResult>>> Handle(
        ListCompanyAppointmentsQuery query, CancellationToken cancellationToken)
    {
        var accountId = _session.GetUserId();
        if (!accountId.HasValue || accountId.Value == Guid.Empty)
            return ServiceResult<PageResult<ScheduleEntryResult>>.Unauthorized();
        if (query.From.HasValue && query.To.HasValue && query.From > query.To)
            return ServiceResult<PageResult<ScheduleEntryResult>>.Failure("Khoảng thời gian không hợp lệ.");
        if (!await _db.AdminCompanies.AnyAsync(
                item => item.Id == accountId.Value && item.CompanyId == query.CompanyId, cancellationToken) &&
            !await _db.Admins.AnyAsync(item => item.Id == accountId.Value, cancellationToken))
            return ServiceResult<PageResult<ScheduleEntryResult>>.Forbidden();
        var entries = _db.ScheduleEntries.AsNoTracking().Where(item => item.CompanyId == query.CompanyId);
        if (query.From.HasValue)
        {
            var fromUtc = new DateTimeOffset(query.From.Value.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            entries = entries.Where(item => item.EndsAtUtc >= fromUtc);
        }
        if (query.To.HasValue)
        {
            var toUtc = new DateTimeOffset(query.To.Value.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            entries = entries.Where(item => item.StartsAtUtc < toUtc);
        }
        var rows = await entries.OrderBy(item => item.StartsAtUtc)
            .Select(item => new ScheduleEntryResult(item.Id, item.Name, item.StartsAtUtc,
                item.EndsAtUtc, item.Location, item.Category.ToString()))
            .ToArrayAsync(cancellationToken);
        return ServiceResult<PageResult<ScheduleEntryResult>>.Success(
            new PageResult<ScheduleEntryResult>(rows, 1, rows.Length, rows.Length));
    }
}
