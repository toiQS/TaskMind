using System.Globalization;

namespace TaskMind.Apps.Models.Companies;

public sealed record CompanyManagementAction(
    string Key,
    string Label,
    string ConfirmationText,
    bool RequiresReason);

