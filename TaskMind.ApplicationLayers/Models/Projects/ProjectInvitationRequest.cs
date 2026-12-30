namespace TaskMind.ApplicationLayer.Models.Projects;

/// <summary>
///     Invitation details for adding a collaborator to a project.
/// <para>VI: Thông tin lời mời cộng tác viên vào dự án.</para>
/// </summary>
public sealed record ProjectInvitationRequest(string Email, string Role, string Message);
