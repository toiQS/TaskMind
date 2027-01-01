using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.ApplicationLayers.Models.Requests;
using TaskMind.DomainLayers.Entities.ProjectGroups;

namespace TaskMind.ApplicationLayers.Models.Results;

#region Project
/// <summary>
///     Source environment metadata returned to project contributors.
/// <para>VI: Thông tin môi trường mã nguồn trả về cho cộng tác viên dự án.</para>
/// </summary>
public sealed record ProjectEnvironmentResult(Guid Id, string Name, string RepositoryPath, string Branch, string Status);

/// <summary>
///     A saved version of a project file or source artifact.
/// <para>VI: Phiên bản tệp hoặc mã nguồn được lưu trong workspace dự án.</para>
/// </summary>
public sealed record ProjectFileVersionResult(Guid Id, string Path, string Version, string? Author, DateTimeOffset CreatedAt);

/// <summary>
///     A project member and their assigned role.
/// <para>VI: Thành viên và vai trò của họ trong một dự án.</para>
/// </summary>
public sealed record ProjectMemberResult(Guid UserId, string DisplayName, string Role, string Status);

/// <summary>
///     A milestone and its progress state in a project.
/// <para>VI: Mốc tiến độ của dự án.</para>
/// </summary>
public sealed record ProjectMilestoneResult(Guid Id, string Name, DateOnly DueDate, string Status, int CompletionPercentage);

/// <summary>
///     Project completion percentage and its milestone list.
/// <para>VI: Tiến độ và danh sách mốc của dự án.</para>
/// </summary>
public sealed record ProjectProgressResult(Guid ProjectId, int CompletionPercentage, IReadOnlyList<ProjectMilestoneResult> Milestones);

/// <summary>
///     Details of a personal, course or organization project.
/// <para>VI: Thông tin dự án cá nhân, lớp học hoặc tổ chức.</para>
/// </summary>
public sealed record ProjectResult(
    Guid Id,
    string Name,
    string Description,
    string Status,
    string OwnerName,
    DateTimeOffset UpdatedAt);

/// <summary>
///     Project source revision details and review state.
/// <para>VI: Thông tin bản sửa đổi mã nguồn dự án và trạng thái xem xét.</para>
/// </summary>
public sealed record ProjectRevisionResult(Guid Id, string Version, string Author, string Status, DateTimeOffset CreatedAt);

/// <summary>
///     A task belonging to a project or milestone.
/// <para>VI: Công việc thuộc dự án hoặc mốc tiến độ.</para>
/// </summary>
public sealed record ProjectTaskResult(Guid Id, string Title, string Status, Guid? AssigneeId, DateOnly? DueDate);

/// <summary>
///     Registered project workspace details returned to a collaborator.
/// <para>VI: Thông tin workspace dự án đã đăng ký trả về cho cộng tác viên.</para>
/// </summary>
public sealed record ProjectWorkspaceResult(Guid Id, string Name, string Environment, string Status);

public sealed record ProjectRepositoryResult(
    Guid Id,
    string StorageProvider,
    string StorageRootRef,
    IReadOnlyList<ProjectEnvironmentResult> Environments);

public sealed record ProjectWorkspaceSnapshotResult(
    Guid WorkspaceId,
    Guid? RevisionId,
    string? RevisionMessage,
    IReadOnlyList<RevisionFile> Files);

public sealed record RevisionPromotionResult(
    Guid Id,
    Guid RevisionId,
    string TargetEnvironment,
    string Actor,
    DateTimeOffset PromotedAt);
#endregion
