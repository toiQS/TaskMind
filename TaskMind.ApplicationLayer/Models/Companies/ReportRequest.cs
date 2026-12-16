namespace TaskMind.ApplicationLayer.Models.Companies;

/// <summary>
///     Filters report data by date range and optional category.
/// <para>VI: Yêu cầu lọc dữ liệu báo cáo theo khoảng thời gian.</para>
/// </summary>
public sealed record ReportRequest(DateOnly From, DateOnly To, string? Category);
