namespace TaskMind.ApplicationLayer.Models.Recruitment;

/// <summary>
///     Applies for a job using a resume reference and optional cover letter.
/// <para>VI: Ứng tuyển việc làm bằng hồ sơ và lời nhắn tùy chọn.</para>
/// </summary>
public sealed record JobApplicationRequest(string ResumeReference, string? CoverLetter);
