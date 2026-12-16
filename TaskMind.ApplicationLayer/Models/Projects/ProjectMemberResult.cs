namespace TaskMind.ApplicationLayer.Models.Projects;

/// <summary>
///     A project member and their assigned role.
/// <para>VI: Thành viên và vai trò của họ trong một dự án.</para>
/// </summary>
public sealed record ProjectMemberResult(Guid UserId, string DisplayName, string Role, string Status);
