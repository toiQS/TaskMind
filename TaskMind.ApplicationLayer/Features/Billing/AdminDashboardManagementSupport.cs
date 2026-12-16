using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Carries project status count data returned by application operations.</summary>
public sealed record ProjectStatusCountDto(string Status, int Count);

/// <summary>Carries revenue bucket data returned by application operations.</summary>
public sealed record RevenueBucketDto(
    string? Period, string? SourceType, string Currency, decimal Amount, int InvoiceCount);

/// <summary>Carries admin dashboard data returned by application operations.</summary>
public sealed record AdminDashboardDto(
    int ApprovedCompanies,
    int PendingCompanies,
    int ApprovedSchools,
    int PendingSchools,
    int Users,
    int Staff,
    int Students,
    int Teachers,
    IReadOnlyCollection<ProjectStatusCountDto> ProjectsByStatus,
    int ActiveExchangeContracts,
    IReadOnlyCollection<InvoiceDto> RecentInvoices);

/// <summary>Carries revenue dashboard data returned by application operations.</summary>
public sealed record RevenueDashboardDto(
    DateOnly From,
    DateOnly To,
    string GroupBy,
    IReadOnlyCollection<RevenueBucketDto> Items);

/// <summary>Carries admin account dashboard data returned by application operations.</summary>
public sealed record AdminAccountDashboardDto(int Users, int Staff, int Students, int Teachers);

/// <summary>Carries admin project dashboard data returned by application operations.</summary>
public sealed record AdminProjectDashboardDto(IReadOnlyCollection<ProjectStatusCountDto> Items);

internal static class AdminDashboardRules
{
    /// <summary>Retrieves the admin account used by the dashboard workflow.</summary>
    public static async Task<Admin?> GetAdmin(
        IApplicationDbContext db, ICurrentSessionProvider session, CancellationToken ct)
    {
        var accountId = session.GetUserId();
        if (!accountId.HasValue || accountId.Value == Guid.Empty)
            return null;
        var admin = await db.Admins.SingleOrDefaultAsync(item => item.Id == accountId.Value, ct);
        return admin is { IsVerified: true, Status: EntityStatus.Active } ? admin : null;
    }

    /// <summary>Returns project counts grouped by project status.</summary>
    public static async Task<IReadOnlyCollection<ProjectStatusCountDto>> GetProjectCounts(
        IApplicationDbContext db, CancellationToken ct)
    {
        var counts = await db.Projects.AsNoTracking()
            .GroupBy(item => item.ProjectStatus)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.Status, item => item.Count, ct);
        return Enum.GetValues<ProjectStatus>()
            .Select(status => new ProjectStatusCountDto(status.ToString(),
                counts.TryGetValue(status, out var count) ? count : 0))
            .ToArray();
    }

    /// <summary>Retrieves recent invoices for the admin dashboard.</summary>
    public static async Task<IReadOnlyCollection<InvoiceDto>> GetRecentInvoices(
        IApplicationDbContext db, int count, CancellationToken ct)
    {
        var items = await db.Invoices.AsNoTracking()
            .OrderByDescending(item => item.CreateAt)
            .ThenByDescending(item => item.Id)
            .Take(count)
            .ToListAsync(ct);
        return items.Select(InvoiceMapping.ToDto).ToArray();
    }
}
