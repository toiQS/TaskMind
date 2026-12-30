namespace TaskMind.ApplicationLayer.Models.Education;

/// <summary>
///     Opens or closes registration for a course offering.
/// <para>VI: Thay đổi trạng thái mở đăng ký của đợt khóa học.</para>
/// </summary>
public sealed record CourseRegistrationRequest(bool IsOpen);
