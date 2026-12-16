using System.Globalization;

namespace TaskMind.Apps.Models.Companies;

public sealed record CompanyManagementRecord(
    Guid Id,
    string Title,
    string Subtitle,
    string Status,
    string Description,
    string Symbol,
    IReadOnlyList<CompanyManagementDetail> Details,
    IReadOnlyList<CompanyManagementAction> Actions,
    CompanyRecruitmentSalary? RecruitmentSalary = null,
    string? ElectronicContent = null,
    CompanyRecruitmentDetails? RecruitmentDetails = null);

