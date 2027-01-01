using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.ApplicationLayers.Models.Requests;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Models.Results;

#region Contract
/// <summary>
///     Agreement or exchange contract between parties.
/// <para>VI: Thỏa thuận hoặc hợp đồng trao đổi giữa các bên.</para>
/// </summary>
public sealed record ContractResult(Guid Id, string Title, string Status, DateOnly? StartsOn, DateOnly? EndsOn, decimal? Amount);
#endregion

#region Report
/// <summary>
///     Financial or activity report for a selected period.
/// <para>VI: Báo cáo tài chính hoặc hoạt động theo kỳ.</para>
/// </summary>
public sealed record ReportResult(string Title, DateOnly From, DateOnly To, decimal? Total, IReadOnlyList<ReportRowResult> Rows);

/// <summary>
///     A single data row in a report.
/// <para>VI: Một dòng số liệu trong báo cáo.</para>
/// </summary>
public sealed record ReportRowResult(
    string Label,
    string Category,
    decimal Amount,
    DateOnly Date,
    CompanyFinancialEntryType? Type = null);
#endregion
