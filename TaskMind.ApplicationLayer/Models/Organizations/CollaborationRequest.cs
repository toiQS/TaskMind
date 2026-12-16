namespace TaskMind.ApplicationLayer.Models.Organizations;

/// <summary>
///     Collaboration request exchanged between a company and a school.
/// <para>VI: Yêu cầu hợp tác giữa công ty và trường học.</para>
/// </summary>
public sealed record CollaborationRequest(Guid SchoolId, string Purpose, string Message);
