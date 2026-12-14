using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Represents a query that retrieves the admin revenue dashboard.</summary>
public sealed record GetAdminRevenueDashboardQuery(DateOnly? From, DateOnly? To, string? GroupBy)
    : IRequest<ServiceResult<RevenueDashboardDto>>;

/// <summary>Handles the admin revenue dashboard retrieval workflow.</summary>
public sealed class GetAdminRevenueDashboardHandler
    : IRequestHandler<GetAdminRevenueDashboardQuery, ServiceResult<RevenueDashboardDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public GetAdminRevenueDashboardHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Retrieves data for the query to retrieve admin revenue dashboard.</summary>
    public async Task<ServiceResult<RevenueDashboardDto>> Handle(
        GetAdminRevenueDashboardQuery query, CancellationToken ct)
    {
        if (await AdminDashboardRules.GetAdmin(_db, _session, ct) is null)
            return ServiceResult<RevenueDashboardDto>.Forbidden();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var from = query.From ?? new DateOnly(today.Year, today.Month, 1).AddMonths(-11);
        var to = query.To ?? today;
        if (from > to || to.DayNumber - from.DayNumber > 366 * 5)
            return ServiceResult<RevenueDashboardDto>.Failure(
                "Khoảng thời gian phải hợp lệ và không vượt quá 5 năm.");

        var groupBy = string.IsNullOrWhiteSpace(query.GroupBy)
            ? "source-month"
            : query.GroupBy.Trim().ToLowerInvariant();
        if (groupBy is not ("month" or "source" or "source-month"))
            return ServiceResult<RevenueDashboardDto>.Failure(
                "groupBy phải là month, source hoặc source-month.");

        var startUtc = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var paymentsQuery = _db.Invoices.AsNoTracking()
            .Where(item => item.InvoiceStatus == InvoiceStatus.Paid &&
                           item.PaidAtUtc.HasValue &&
                           item.PaidAtUtc.Value >= startUtc);
        if (to == DateOnly.MaxValue)
        {
            var endInclusiveUtc = to.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
            paymentsQuery = paymentsQuery.Where(item => item.PaidAtUtc!.Value <= endInclusiveUtc);
        }
        else
        {
            var endExclusiveUtc = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            paymentsQuery = paymentsQuery.Where(item => item.PaidAtUtc!.Value < endExclusiveUtc);
        }
        var payments = await paymentsQuery
            .Select(item => new
            {
                item.PaidAtUtc,
                item.SourceType,
                item.Amount.Amount,
                item.Amount.Currency
            })
            .ToListAsync(ct);

        var buckets = payments
            .Select(item => new
            {
                Period = item.PaidAtUtc!.Value.ToString("yyyy-MM"),
                SourceType = item.SourceType.ToString(),
                item.Currency,
                item.Amount
            })
            .GroupBy(item => new
            {
                Period = groupBy == "source" ? null : item.Period,
                SourceType = groupBy == "month" ? null : item.SourceType,
                item.Currency
            })
            .OrderBy(group => group.Key.Period)
            .ThenBy(group => group.Key.SourceType)
            .ThenBy(group => group.Key.Currency)
            .Select(group => new RevenueBucketDto(
                group.Key.Period,
                group.Key.SourceType,
                group.Key.Currency,
                group.Sum(item => item.Amount),
                group.Count()))
            .ToArray();

        return ServiceResult<RevenueDashboardDto>.Success(
            new RevenueDashboardDto(from, to, groupBy, buckets));
    }
}
