using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Entities.ProjectGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Models.Requests;

#region Project
/// <summary>Identifies the course to associate with a project.</summary>
public sealed record ProjectCourseLinkRequest(Guid CourseId);

public sealed record CreateProjectRepositoryRequest(ProjectStorageProvider StorageProvider, string StorageRootRef);

/// <summary>
///     Source environment configuration used by a project's contributors.
/// <para>VI: Cấu hình môi trường mã nguồn dùng bởi các cộng tác viên dự án.</para>
/// </summary>
public sealed record ProjectEnvironmentRequest(string Name, string RepositoryPath, string Branch);

/// <summary>
///     Fields for saving a project file version, including its path and content or storage
///     reference.
/// <para>VI: Lưu phiên bản tệp dự án, gồm đường dẫn và nội dung hoặc tham chiếu lưu trữ.</para>
/// </summary>
public sealed record ProjectFileVersionRequest(
    string Path, string Version, string StorageReference, string ChangeSummary);

/// <summary>
///     Invitation details for adding a collaborator to a project.
/// <para>VI: Thông tin lời mời cộng tác viên vào dự án.</para>
/// </summary>
public sealed record ProjectInvitationRequest(string Email, string Role, string Message);

/// <summary>
///     Invites or adds a user to a project.
/// <para>VI: Mời hoặc thêm người dùng vào dự án.</para>
/// </summary>
public sealed record ProjectMemberRequest(Guid UserId, string Role, string? Message);

/// <summary>
///     Fields used to create or update a project milestone.
/// <para>VI: Tạo hoặc chỉnh sửa mốc tiến độ dự án.</para>
/// </summary>
public sealed record ProjectMilestoneRequest(string Name, string Description, DateOnly DueDate);

/// <summary>
///     Requirement details and completion state for a project milestone.
/// <para>VI: Thông tin yêu cầu và trạng thái hoàn thành của cột mốc dự án.</para>
/// </summary>
public sealed record ProjectMilestoneRequirementRequest(string Title, bool IsComplete);

/// <summary>
///     Promotes a reviewed revision to the requested target environment.
/// <para>VI: Phát hành bản sửa đổi đã xem xét lên môi trường đích được yêu cầu.</para>
/// </summary>
public sealed record ProjectPromotionRequest(Guid RevisionId, string TargetEnvironment);

/// <summary>
///     Fields used to create or update a project, including visibility and description.
/// <para>VI: Tạo hoặc cập nhật dự án cùng phạm vi và thông tin mô tả.</para>
/// </summary>
public sealed record ProjectRequest(string Name, string Description, string Visibility, Guid? CourseId);

/// <summary>
///     Metadata for a project source revision submitted by a collaborator.
/// <para>VI: Thông tin bản sửa đổi mã nguồn dự án do cộng tác viên gửi.</para>
/// </summary>
public sealed record ProjectRevisionRequest(
    Guid WorkspaceId,
    Guid? BaseRevisionId,
    string Message,
    IReadOnlyCollection<RevisionFile> Files);

/// <summary>
///     Review decision and feedback for a submitted project revision.
/// <para>VI: Quyết định đánh giá và phản hồi cho bản sửa đổi dự án đã gửi.</para>
/// </summary>
public sealed record ProjectRevisionReviewRequest(bool Approved, string Comment);

/// <summary>
///     Fields used to create or update a project task.
/// <para>VI: Tạo hoặc cập nhật công việc dự án.</para>
/// </summary>
public sealed record ProjectTaskRequest(string Title, string Description, Guid? AssigneeId, DateOnly? DueDate, string Status);

/// <summary>
///     Project workspace registration and source environment details.
/// <para>VI: Thông tin đăng ký workspace dự án và môi trường mã nguồn.</para>
/// </summary>
public sealed record ProjectWorkspaceRequest(string Name, string Environment, string StorageReference);
#endregion
