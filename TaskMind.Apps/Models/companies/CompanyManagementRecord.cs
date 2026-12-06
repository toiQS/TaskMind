using System.Globalization;

namespace TaskMind.Apps.Models.Companies;

public sealed record CompanyManagementRecord(
    string Id,
    string Title,
    string Subtitle,
    string Status,
    string Description,
    string Symbol,
    IReadOnlyList<CompanyManagementDetail> Details,
    IReadOnlyList<CompanyManagementAction> Actions,
    CompanyRecruitmentSalary? RecruitmentSalary = null,
    string? ElectronicContent = null);

