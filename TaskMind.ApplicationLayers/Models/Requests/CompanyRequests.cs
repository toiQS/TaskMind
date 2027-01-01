using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Models.Requests;

#region Contract
/// <summary>
///     Fields used to create a contract or propose exchange terms.
/// <para>VI: Tạo hợp đồng hoặc đề xuất điều khoản trao đổi.</para>
/// </summary>
public sealed record ContractRequest(
    Guid PartnerCompanyId, string Title, string Terms, decimal? Amount, DateOnly? StartsOn, DateOnly? EndsOn);
#endregion

#region Financial
public sealed record CreateCompanyFinancialEntryRequest(
    string Label,
    string Category,
    decimal Amount,
    DateOnly Date,
    CompanyFinancialEntryType Type);
#endregion



#region Report
/// <summary>
///     Filters report data by date range and optional category.
/// <para>VI: Yêu cầu lọc dữ liệu báo cáo theo khoảng thời gian.</para>
/// </summary>
public sealed record ReportRequest(DateOnly From, DateOnly To, string? Category);
#endregion
