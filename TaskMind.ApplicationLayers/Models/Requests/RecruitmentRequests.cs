using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.ApplicationLayers.Models.Results;

namespace TaskMind.ApplicationLayers.Models.Requests;

#region Job
/// <summary>
///     Moves a job application to its next recruitment status.
/// <para>VI: Chuyển đơn ứng tuyển sang trạng thái tuyển dụng tiếp theo.</para>
/// </summary>
public sealed record JobApplicationDecisionRequest(string Status, string Note);

/// <summary>
///     Applies for a job using a resume reference and optional cover letter.
/// <para>VI: Ứng tuyển việc làm bằng hồ sơ và lời nhắn tùy chọn.</para>
/// </summary>
public sealed record JobApplicationRequest(string ResumeReference, string? CoverLetter);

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
#endregion

#region Review
/// <summary>
///     Submits a rating and comment after interacting with a profile.
/// <para>VI: Gửi đánh giá và nhận xét sau khi tương tác với một hồ sơ.</para>
/// </summary>
public sealed record ReviewRequest(
    Guid SubjectId,
    int Rating,
    string Comment,
    string TargetType = "User");
#endregion
