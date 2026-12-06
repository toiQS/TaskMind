using System.Globalization;

namespace TaskMind.Apps.Models.Companies;

public sealed record CompanyReportRow(
    string Category,
    int Total,
    int InProgress,
    int Completed,
    int NeedsAttention);

