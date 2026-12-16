namespace TaskMind.ApplicationLayer.Models.Projects;

/// <summary>
///     Registered project workspace details returned to a collaborator.
/// <para>VI: Thông tin workspace dự án đã đăng ký trả về cho cộng tác viên.</para>
/// </summary>
public sealed record ProjectWorkspaceResult(Guid Id, string Name, string Environment, string Status);
