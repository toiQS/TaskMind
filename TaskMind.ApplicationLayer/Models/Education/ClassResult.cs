namespace TaskMind.ApplicationLayer.Models.Education;

/// <summary>
///     A school class and its current enrollment count.
/// <para>VI: Lớp học và số lượng học viên hiện tại.</para>
/// </summary>
public sealed record ClassResult(Guid Id, string Name, string Description, Guid? TeacherId,
    int StudentCount, string Status);
