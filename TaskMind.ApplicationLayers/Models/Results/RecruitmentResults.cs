using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.ApplicationLayers.Models.Requests;

namespace TaskMind.ApplicationLayers.Models.Results;

#region Job
/// <summary>
///     A job application and its current processing status.
/// <para>VI: Đơn ứng tuyển việc làm và trạng thái xử lý.</para>
/// </summary>
public sealed record JobApplicationResult(Guid Id, Guid JobId, string ApplicantName, string Status, DateTimeOffset AppliedAt);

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
#endregion

#region Review
/// <summary>
///     A public review of a user, school or company.
/// <para>VI: Đánh giá công khai dành cho người dùng, trường học hoặc công ty.</para>
/// </summary>
public sealed record ReviewResult(Guid Id, string Author, int Rating, string Comment, DateTimeOffset CreatedAt);
#endregion
