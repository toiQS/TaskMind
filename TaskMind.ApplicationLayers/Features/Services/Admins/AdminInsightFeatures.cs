using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Admins;

public sealed record GetRoleDashboardQuery(string Role) : IRequest<ServiceResult<DashboardResult>>;
public sealed record GetAdminRevenueQuery(DateOnly From, DateOnly To) : IRequest<ServiceResult<ReportResult>>;
public sealed record ListAuditLogsQuery(Guid? ActorId, string? EntityType, DateTimeOffset? From,
    DateTimeOffset? To, int Page, int PageSize) : IRequest<ServiceResult<PageResult<AuditLogItemDto>>>;

public sealed class AdminInsightHandlers(IApplicationDbContext db, ICurrentSessionProvider session,
    IAuditLogReader audits) :
    IRequestHandler<GetRoleDashboardQuery, ServiceResult<DashboardResult>>,
    IRequestHandler<GetAdminRevenueQuery, ServiceResult<ReportResult>>,
    IRequestHandler<ListAuditLogsQuery, ServiceResult<PageResult<AuditLogItemDto>>>
{
    public async Task<ServiceResult<DashboardResult>> Handle(GetRoleDashboardQuery q, CancellationToken ct)
    {
        if (!string.Equals(q.Role, "Admin", StringComparison.OrdinalIgnoreCase))
            return ServiceResult<DashboardResult>.Failure("Chưa hỗ trợ bảng điều khiển cho vai trò này.");
        return await db.Read(session, async () =>
        {
            static DashboardMetricResult M(string label, int value) => new(label, value.ToString(), "");
            DashboardMetricResult[] metrics =
            [
                M("Người dùng", await db.Users.CountAsync(u => u.Status != EntityStatus.Deleted, ct)),
                M("Công ty chờ duyệt", await db.Companies.CountAsync(c => c.Status == EntityStatus.Pending, ct)),
                M("Trường chờ duyệt", await db.Schools.CountAsync(s => s.Status == EntityStatus.Pending, ct)),
                M("Kỹ năng chờ duyệt", await db.Skills.CountAsync(s => !s.IsApproved && s.Status == EntityStatus.Active, ct)),
                M("Đề thi chờ duyệt", await db.TestPapers.CountAsync(t => !t.IsApproved && t.Status == EntityStatus.Active, ct)),
                M("Tranh chấp", await db.ExchangeItems.CountAsync(i => i.Progress == ExchangeStatus.Disputed, ct)),
                M("Báo cáo dự án", await db.ProjectReports.CountAsync(r => r.IsUpheld == null, ct)),
                M("Phí chưa thu", await db.PlatformFees.CountAsync(f => f.Progress == FeeStatus.Unpaid, ct)),
                M("Dự án", await db.Projects.CountAsync(ct))
            ];
            return ServiceResult<DashboardResult>.Success(new("Admin", metrics, [], []));
        }, ct);
    }

    // PlatformFee chưa có PaidAt nên tạm dùng UpdateAt (thời điểm chuyển sang Paid).
    public Task<ServiceResult<ReportResult>> Handle(GetAdminRevenueQuery q, CancellationToken ct) =>
        db.Read(session, async () =>
        {
            if (q.To < q.From || q.To == DateOnly.MaxValue)
                return ServiceResult<ReportResult>.Failure("Khoảng thời gian không hợp lệ.");
            var from = q.From.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            var to = q.To.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            var fees = await db.PlatformFees.AsNoTracking()
                .Where(f => f.Progress == FeeStatus.Paid && f.UpdateAt >= from && f.UpdateAt < to)
                .Select(f => new { f.UpdateAt, f.Kind, f.Amount }).ToListAsync(ct);
            var rows = fees.GroupBy(f => (f.UpdateAt.Year, f.UpdateAt.Month, f.Kind))
                .OrderBy(g => g.Key)
                .Select(g => new ReportRowResult($"{g.Key.Year}-{g.Key.Month:00}", g.Key.Kind.ToString(),
                    g.Sum(x => x.Amount), new DateOnly(g.Key.Year, g.Key.Month, 1))).ToArray();
            return ServiceResult<ReportResult>.Success(new("Doanh thu nền tảng", q.From, q.To,
                rows.Sum(r => r.Amount), rows));
        }, ct);

    public Task<ServiceResult<PageResult<AuditLogItemDto>>> Handle(ListAuditLogsQuery q, CancellationToken ct) =>
        db.Read(session, async () => ServiceResult<PageResult<AuditLogItemDto>>.Success(
            await audits.ListAsync(q.ActorId, q.EntityType, q.From, q.To, q.Page, q.PageSize, ct)), ct);
}
