namespace TaskMind.ApplicationLayer.Models.Companies;

/// <summary>
///     A single data row in a report.
/// <para>VI: Một dòng số liệu trong báo cáo.</para>
/// </summary>
public sealed record ReportRowResult(string Label, string Category, decimal Amount, DateOnly Date);
