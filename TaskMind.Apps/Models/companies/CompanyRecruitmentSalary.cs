using System.Globalization;

namespace TaskMind.Apps.Models.Companies;

public sealed record CompanyRecruitmentSalary(decimal Minimum, decimal? Maximum)
{
    public bool IsRange => Maximum.HasValue;
    public string Label => Maximum is decimal maximum
        ? $"{Format(Minimum)} - {Format(maximum)} VNĐ/tháng"
        : $"{Format(Minimum)} VNĐ/tháng";

    private static string Format(decimal amount) =>
        amount.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"));
}

