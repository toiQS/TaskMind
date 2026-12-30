namespace TaskMind.ApplicationLayer.Models.Education;

/// <summary>
///     Fields used to create or update a school class.
/// <para>VI: Tạo hoặc cập nhật lớp học.</para>
/// </summary>
public sealed record ClassRequest(string Name, string? Description, Guid? TeacherId);
