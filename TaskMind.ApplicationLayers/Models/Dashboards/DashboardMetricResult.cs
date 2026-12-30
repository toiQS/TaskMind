namespace TaskMind.ApplicationLayer.Models.Dashboards;

/// <summary>
///     A summarized metric displayed on a dashboard.
/// <para>VI: Một chỉ số tổng hợp trên dashboard.</para>
/// </summary>
public sealed record DashboardMetricResult(string Label, string Value, string Trend);
