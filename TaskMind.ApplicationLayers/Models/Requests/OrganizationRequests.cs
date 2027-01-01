using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using TaskMind.DomainLayers.Enums;
using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.ApplicationLayers.Models.Results;

namespace TaskMind.ApplicationLayers.Models.Requests;

#region Assign
/// <summary>Staff member selected to receive an approved training program.</summary>
public sealed record AssignCompanyTrainingProgramRequest
{
    [Required]
    public required Guid StaffId { get; init; }
}
#endregion

#region Collaboration
/// <summary>
///     Collaboration request exchanged between a company and a school.
/// <para>VI: Yêu cầu hợp tác giữa công ty và trường học.</para>
/// </summary>
public sealed record CollaborationRequest(Guid SchoolId, string Purpose, string Message);

public sealed record CreateCompanyCollaborationRequest(Guid TargetCompanyId, string Purpose, string Message);
#endregion

#region Company
/// <summary>Requested completion or cancellation state for a company appointment.</summary>
public sealed record CompanyAppointmentStatusRequest
{
    [Required, StringLength(20)]
    public required string Status { get; init; }
}

/// <summary>A project-linked step proposed as part of a company training program.</summary>
public sealed record CompanyTrainingTaskRequest
{
    [Required]
    public required Guid ProjectId { get; init; }

    [Required, StringLength(1000, MinimumLength = 1)]
    public required string Requirement { get; init; }
}
#endregion

#region Forward
public sealed record ForwardStudentNominationRequest(Guid CompanyId);
#endregion

#region Nomination
/// <summary>
///     Decision to accept or decline a student nomination, with an optional note.
/// <para>VI: Quyết định chấp nhận hoặc từ chối đề cử học viên.</para>
/// </summary>
public sealed record NominationDecisionRequest(string Decision, string Note);
#endregion

#region Organization
/// <summary>
///     Reason recorded when an administrator rejects a registration or nomination.
/// <para>VI: Lý do được lưu khi quản trị viên từ chối đăng ký hoặc đề cử.</para>
/// </summary>
public sealed record OrganizationDecisionRequest(string Reason);

/// <summary>
///     Invitation details for adding a member to a company or school.
/// <para>VI: Lời mời thành viên vào công ty hoặc trường học.</para>
/// </summary>
public sealed record OrganizationMemberRequest(string Email, string MemberType, string? Role);

/// <summary>
///     Recruitment permission assigned to a staff member.
/// <para>VI: Quyền quản lý tuyển dụng được cấp cho nhân viên.</para>
/// </summary>
public sealed record OrganizationPermissionRequest(bool CanManageRecruitment);

/// <summary>
///     Fields used to create or update basic company or school information.
/// <para>VI: Tạo hoặc cập nhật thông tin cơ bản của công ty/trường học.</para>
/// </summary>
public sealed record OrganizationRequest(string Name, string Email, string Phone, string Address, string Description);
public sealed record OrganizationAddressDto(string Street, string City, string Country);
public sealed record OrganizationUpdateDto(
    string Name, string Description, string Email, string Phone, OrganizationAddressDto Address);
#endregion

#region Reject
/// <summary>Reason supplied by an administrator when rejecting a training program.</summary>
public sealed record RejectCompanyTrainingProgramRequest
{
    [Required, StringLength(500, MinimumLength = 1)]
    public required string Reason { get; init; }
}
#endregion

#region Staff
public sealed record StaffDepartmentRoleRequest(
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    DepartmentType Department,
    int PositionCode);
#endregion

#region Student
/// <summary>
///     Fields for nominating a student to a company for an internship or job opportunity.
/// <para>VI: Đề cử học viên tới công ty để nhận cơ hội thực tập hoặc việc làm.</para>
/// </summary>
public sealed record StudentNominationRequest(
    Guid StudentId,
    Guid? CompanyId,
    string Source,
    Guid? TeacherId,
    string TargetPosition,
    string Skills,
    string Achievement,
    bool StudentConsentConfirmed);

/// <summary>
///     Target school organization for a student transfer.
/// <para>VI: Trường học đích trong yêu cầu chuyển trường của học viên.</para>
/// </summary>
public sealed record StudentTransferRequest(Guid TargetSchoolId);
#endregion

#region Submit
/// <summary>Content submitted by a company trainer for review.</summary>
public sealed record SubmitCompanyTrainingProgramRequest
{
    [Required, StringLength(200, MinimumLength = 1)]
    public required string Title { get; init; }

    [Required, StringLength(200, MinimumLength = 1)]
    public required string Topic { get; init; }

    [Required, StringLength(4000, MinimumLength = 1)]
    public required string Requirements { get; init; }

    [Required, MinLength(1), MaxLength(500)]
    public required IReadOnlyList<CompanyTrainingTaskRequest> Tasks { get; init; }
}
#endregion

#region Update
/// <summary>Completion state submitted by the staff member assigned to a training program.</summary>
public sealed record UpdateCompanyTrainingTaskRequest(bool IsCompleted);
#endregion
