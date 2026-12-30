namespace TaskMind.ApplicationLayer.Models.Projects;

/// <summary>
///     Metadata for a project source revision submitted by a collaborator.
/// <para>VI: Thông tin bản sửa đổi mã nguồn dự án do cộng tác viên gửi.</para>
/// </summary>
public sealed record ProjectRevisionRequest(
    Guid WorkspaceId,
    Guid? BaseRevisionId,
    string Message,
    IReadOnlyCollection<TaskMind.DomainLayer.TaskMind.Domain.Entities.RevisionFileEntryInput> Files);
