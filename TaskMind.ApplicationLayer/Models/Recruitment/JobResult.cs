namespace TaskMind.ApplicationLayer.Models.Recruitment;

/// <summary>
///     A job posting with its work, compensation and qualification details.
/// <para>VI: Tin tuyển dụng cùng thông tin công việc, đãi ngộ và yêu cầu ứng tuyển.</para>
/// </summary>
public sealed record JobResult(
    Guid Id,
    string Title,
    string CompanyName,
    string Location,
    string EmploymentType,
    string Status,
    string Position = "",
    string WorkingTime = "",
    decimal? SalaryMin = null,
    decimal? SalaryMax = null,
    string Benefits = "",
    string Description = "",
    string Requirements = "");
