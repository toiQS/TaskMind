using System.Globalization;

namespace TaskMind.Apps.Models.Companies;

public sealed record CompanyFinancialEntry(
    string Id,
    string Type,
    string Category,
    string Description,
    decimal Amount,
    string Date)
{
    public string AmountLabel =>
        $"{Amount.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"))} VNĐ";
}

