namespace TaskMind.ApplicationLayer.Models.Companies;

/// <summary>
///     Financial or activity report for a selected period.
/// <para>VI: Báo cáo tài chính hoặc hoạt động theo kỳ.</para>
/// </summary>
public sealed record ReportResult(string Title, DateOnly From, DateOnly To, decimal? Total, IReadOnlyList<ReportRowResult> Rows);
