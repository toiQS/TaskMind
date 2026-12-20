namespace TaskMind.Apps.Models.Companies;

public sealed record CompanyRecruitmentDetails(
    string Position,
    string JobTitle,
    string EmploymentType,
    string WorkingTime,
    CompanyRecruitmentSalary? Salary,
    string Benefits,
    string JobDescription,
    string JobRequirements);
