namespace TaskMind.ApplicationLayer.Models.Organizations;

/// <summary>
///     A student and their related evaluation results.
/// <para>VI: Học viên và kết quả đánh giá liên quan.</para>
/// </summary>
public sealed record StudentResult(Guid Id, string DisplayName, string Email, string ClassName, string Status);
