namespace TaskMind.ApplicationLayer.Models.Dashboards;

/// <summary>
///     A recent activity displayed on a dashboard.
/// <para>VI: Một hoạt động gần đây trên dashboard.</para>
/// </summary>
public sealed record DashboardActivityResult(string Title, string Description, DateTimeOffset OccurredAt);
