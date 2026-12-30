namespace TaskMind.ApplicationLayer.Models.Assessments;

/// <summary>
///     Credential issued after an assessment or skill level has been verified.
/// <para>VI: Chứng chỉ được cấp sau khi xác minh bài đánh giá hoặc cấp độ kỹ năng.</para>
/// </summary>
public sealed record CertificateResult(Guid Id, string Title, string VerificationCode, DateTimeOffset IssuedAt, string Status);
