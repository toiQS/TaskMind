namespace TaskMind.ApplicationLayer.Models.Recruitment;

/// <summary>
///     A job application and its current processing status.
/// <para>VI: Đơn ứng tuyển việc làm và trạng thái xử lý.</para>
/// </summary>
public sealed record JobApplicationResult(Guid Id, Guid JobId, string ApplicantName, string Status, DateTimeOffset AppliedAt);
