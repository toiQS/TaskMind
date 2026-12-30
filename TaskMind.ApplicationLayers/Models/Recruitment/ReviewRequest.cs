namespace TaskMind.ApplicationLayer.Models.Recruitment;

/// <summary>
///     Submits a rating and comment after interacting with a profile.
/// <para>VI: Gửi đánh giá và nhận xét sau khi tương tác với một hồ sơ.</para>
/// </summary>
public sealed record ReviewRequest(
    Guid SubjectId,
    int Rating,
    string Comment,
    string TargetType = "User");
