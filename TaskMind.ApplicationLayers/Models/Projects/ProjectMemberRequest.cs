namespace TaskMind.ApplicationLayer.Models.Projects;

/// <summary>
///     Invites or adds a user to a project.
/// <para>VI: Mời hoặc thêm người dùng vào dự án.</para>
/// </summary>
public sealed record ProjectMemberRequest(Guid UserId, string Role, string? Message);
