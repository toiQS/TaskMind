namespace TaskMind.ApplicationLayer.Models.Dashboards;

/// <summary>
///     Overview data displayed on each role's dashboard.
/// <para>VI: Dữ liệu tổng quan hiển thị trên dashboard của từng vai trò.</para>
/// </summary>
public sealed record DashboardResult(
    string Role,
    IReadOnlyList<DashboardMetricResult> Metrics,
    IReadOnlyList<DashboardActivityResult> Activities,
    IReadOnlyList<DashboardShortcutResult> Shortcuts);
