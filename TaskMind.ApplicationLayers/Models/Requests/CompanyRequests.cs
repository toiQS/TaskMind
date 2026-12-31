using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.ApplicationLayers.Models.Results;

namespace TaskMind.ApplicationLayers.Models.Requests;

#region Contract
/// <summary>
///     Fields used to create a contract or propose exchange terms.
/// <para>VI: Tạo hợp đồng hoặc đề xuất điều khoản trao đổi.</para>
/// </summary>
public sealed record ContractRequest(string Title, string Terms, decimal? Amount, DateOnly? StartsOn, DateOnly? EndsOn);
#endregion

#region Create
public sealed record CreateCompanyFinancialEntryRequest(
    FinancialEntryType EntryType,
    string Category,
    string Description,
    decimal Amount,
    string Currency,
    DateTimeOffset? OccurredAtUtc);
#endregion

#region Report
/// <summary>
///     Filters report data by date range and optional category.
/// <para>VI: Yêu cầu lọc dữ liệu báo cáo theo khoảng thời gian.</para>
/// </summary>
public sealed record ReportRequest(DateOnly From, DateOnly To, string? Category);
#endregion
