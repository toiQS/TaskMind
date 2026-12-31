using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.ApplicationLayers.Models.Requests;

namespace TaskMind.ApplicationLayers.Models.Results;

#region Dashboard
/// <summary>
///     A recent activity displayed on a dashboard.
/// <para>VI: Một hoạt động gần đây trên dashboard.</para>
/// </summary>
public sealed record DashboardActivityResult(string Title, string Description, DateTimeOffset OccurredAt);

/// <summary>
///     A summarized metric displayed on a dashboard.
/// <para>VI: Một chỉ số tổng hợp trên dashboard.</para>
/// </summary>
public sealed record DashboardMetricResult(string Label, string Value, string Trend);

/// <summary>
///     Overview data displayed on each role's dashboard.
/// <para>VI: Dữ liệu tổng quan hiển thị trên dashboard của từng vai trò.</para>
/// </summary>
public sealed record DashboardResult(
    string Role,
    IReadOnlyList<DashboardMetricResult> Metrics,
    IReadOnlyList<DashboardActivityResult> Activities,
    IReadOnlyList<DashboardShortcutResult> Shortcuts);

/// <summary>
///     A navigation shortcut displayed on a dashboard.
/// <para>VI: Một lối tắt điều hướng trên dashboard.</para>
/// </summary>
public sealed record DashboardShortcutResult(string Label, string Route);
#endregion
