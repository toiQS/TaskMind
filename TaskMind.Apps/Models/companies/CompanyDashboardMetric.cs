using System.Globalization;

namespace TaskMind.Apps.Models.Companies;

public sealed record CompanyDashboardMetric(
    string Title,
    string Value,
    string Caption,
    string Symbol);

