using System.ComponentModel.DataAnnotations;
using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.ApplicationLayers.Models.Requests;

namespace TaskMind.ApplicationLayers.Models.Results;

#region Collaboration
/// <summary>
///     Collaboration proposal and decision state shared by company and school workspaces.
/// <para>VI: Đề xuất hợp tác và trạng thái quyết định dùng chung giữa không gian công ty và
///     trường học.</para>
/// </summary>
public sealed record CollaborationResult(Guid Id, Guid OrganizationId, string OrganizationName, string Purpose, string Status, DateTimeOffset CreatedAt);
#endregion

#region Company
/// <summary>A training program and its review, assignment, and task progress state.</summary>
public sealed record CompanyTrainingProgramResponse(
    Guid Id,
    Guid CompanyId,
    string Title,
    string Topic,
    string Requirements,
    string Status,
    int? SequenceNumber,
    string CreatedBy,
    DateTimeOffset SubmittedAtUtc,
    string? ReviewNote,
    string? ReviewedBy,
    DateTimeOffset? ReviewedAtUtc,
    Guid? AssignedStaffId,
    string? AssignedStaff,
    DateTimeOffset? AssignedAtUtc,
    int CompletedTaskCount,
    int ProgressPercent,
    bool IsComplete,
    IReadOnlyList<CompanyTrainingTaskResponse> Tasks);

/// <summary>A training step linked to a company project.</summary>
public sealed record CompanyTrainingTaskResponse(
    Guid Id,
    Guid ProjectId,
    string ProjectName,
    string Requirement,
    bool IsCompleted,
    DateTimeOffset? CompletedAtUtc);
#endregion

#region Organization
/// <summary>
///     An organization member, their membership status and access role.
/// <para>VI: Thành viên tổ chức cùng trạng thái và quyền truy cập.</para>
/// </summary>
public sealed record OrganizationMemberResult(
    Guid UserId, string DisplayName, string Email, string MemberType, string Status,
    string? DepartmentRole = null);

public sealed record RecruitmentAccessResult(bool CanManageRecruitment);

/// <summary>
///     Details of a company or school organization.
/// <para>VI: Thông tin tổ chức công ty hoặc trường học.</para>
/// </summary>
public sealed record OrganizationResult(Guid Id, string Name, string OrganizationType, string Email, string Phone, string Status);
#endregion

#region Student
/// <summary>
///     Student nomination details and its current review status.
/// <para>VI: Thông tin đề cử học viên và trạng thái xem xét hiện tại.</para>
/// </summary>
public sealed record StudentNominationResult(Guid Id, Guid StudentId, string StudentName, Guid? CompanyId, string? CompanyName, string Status, string Message, DateTimeOffset CreatedAt);

/// <summary>
///     A student and their related evaluation results.
/// <para>VI: Học viên và kết quả đánh giá liên quan.</para>
/// </summary>
public sealed record StudentResult(Guid Id, string DisplayName, string Email, string ClassName, string Status);
#endregion
