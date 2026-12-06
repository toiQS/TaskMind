using System.Globalization;

namespace TaskMind.Apps.Models.Companies;

public sealed record CompanyActivity(
    string Title,
    string Detail,
    string Status,
    string Time);

