namespace TaskMind.ApplicationLayer.Models.Recruitment;

/// <summary>
///     Fields used to create or update a complete job posting.
/// <para>VI: Các trường dùng để tạo hoặc cập nhật đầy đủ một tin tuyển dụng.</para>
/// </summary>
public sealed record JobRequest(
    string Title,
    string Description,
    string Location,
    string EmploymentType,
    decimal? SalaryMin,
    decimal? SalaryMax,
    string? Position = null,
    string? WorkingTime = null,
    string? Benefits = null,
    string? Requirements = null);
