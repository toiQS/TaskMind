namespace TaskMind.ApplicationLayer.Models.Common;

/// <summary>
///     Shared paginated result for app lists.
/// <para>VI: Kết quả phân trang dùng chung cho danh sách trong app.</para>
/// </summary>
public sealed record PageResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
