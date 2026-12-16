namespace TaskMind.ApplicationLayer.Models.Recruitment;

/// <summary>
///     A public review of a user, school or company.
/// <para>VI: Đánh giá công khai dành cho người dùng, trường học hoặc công ty.</para>
/// </summary>
public sealed record ReviewResult(Guid Id, string Author, int Rating, string Comment, DateTimeOffset CreatedAt);
