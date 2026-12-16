namespace TaskMind.ApplicationLayer.Models.Recruitment;

/// <summary>
///     Fields used to create or update a job posting.
/// <para>VI: Tạo hoặc cập nhật tin tuyển dụng.</para>
/// </summary>
public sealed record JobRequest(string Title, string Description, string Location, string EmploymentType, decimal? SalaryMin, decimal? SalaryMax);
