namespace TaskMind.ApplicationLayer.Models.Education;

/// <summary>
///     Import counts and validation errors that need correction.
/// <para>VI: Kết quả nhập dữ liệu, bao gồm dòng thành công và lỗi cần sửa.</para>
/// </summary>
public sealed record ImportResult(int ImportedCount, int RejectedCount, IReadOnlyList<string> Errors);
