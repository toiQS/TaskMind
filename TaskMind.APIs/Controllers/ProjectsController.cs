using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectApiMemberRequest = TaskMind.ApplicationLayer.Models.Projects.ProjectMemberRequest;
using ProjectApiMilestoneRequirementRequest = TaskMind.ApplicationLayer.Models.Projects.ProjectMilestoneRequirementRequest;
using ProjectApiRequest = TaskMind.ApplicationLayer.Models.Projects.ProjectRequest;

namespace TaskMind.APIs.Controllers;

/// <summary>
///     Implements project discovery, membership, work planning and source-file version flows.
/// <para>VI: Cung cấp các luồng tìm kiếm dự án, thành viên, kế hoạch công việc và phiên bản
///     tệp mã nguồn.</para>
/// </summary>
public sealed class ProjectsController : ApiScaffoldControllerBase
{
    public ProjectsController(IMediator mediator) : base(mediator) { }

    /// <summary>
    ///     Lists projects visible to the current user, optionally filtered by role, status and
    ///     search text.
    /// <para>VI: Liệt kê dự án người dùng hiện tại được phép xem, có thể lọc theo vai trò,
    ///     trạng thái và từ khóa.</para>
    /// </summary>
    [HttpGet("projects")]
    [EndpointSummary("List projects / Liệt kê dự án")]
    public async Task<ActionResult<ApiResult<PageResult<ProjectResult>>>> ListProjects(
        [FromQuery] string? role, [FromQuery] string? status, [FromQuery] string? search,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        await Execute(new ListProjectsQuery(role, status, search, page, pageSize),
            result => new PageResult<ProjectResult>(
                result.Items.Select(item => new ProjectResult(item.Id, item.Title, item.Description,
                    item.Status, item.OwningEntityId?.ToString() ?? "", item.CreatedAtUtc)).ToArray(),
                result.Page, result.PageSize, result.TotalCount), cancellationToken);

    /// <summary>
    ///     Creates a personal, course or organization project.
    /// <para>VI: Tạo dự án cá nhân, dự án khóa học hoặc dự án tổ chức.</para>
    /// </summary>
    [HttpPost("projects")]
    [EndpointSummary("Create project / Tạo dự án")]
    public async Task<ActionResult<ApiResult<ProjectResult>>> CreateProject(
        [FromBody] ProjectApiRequest request,
        CancellationToken cancellationToken)
    {
        var source = request.Visibility.Equals("School", StringComparison.OrdinalIgnoreCase)
            ? "School" : request.Visibility.Equals("Company", StringComparison.OrdinalIgnoreCase)
            ? "Company" : "OpenSource";
        var result = await Mediator.Send(new CreateProjectCommand(
            new TaskMind.ApplicationLayer.Features.Projects.ProjectRequest(
                request.Name, request.Description, source, request.CourseId, false)), cancellationToken);
        return StatusCode(GetStatusCode(result.Status), new ApiResult<ProjectResult>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message,
            result.IsSuccess ? new ProjectResult(result.Data, request.Name, request.Description,
                "InProgress", "", DateTimeOffset.UtcNow) : null));
    }

    /// <summary>
    ///     Returns project metadata and current status for its details screen.
    /// <para>VI: Trả về thông tin và trạng thái hiện tại của dự án để hiển thị
    ///     trang chi tiết.</para>
    /// </summary>
    [HttpGet("projects/{projectId:guid}")]
    [EndpointSummary("Get project / Lấy thông tin dự án")]
    public async Task<ActionResult<ApiResult<ProjectResult>>> GetProject(
        Guid projectId,
        CancellationToken cancellationToken) =>
        await Execute(new GetProjectQuery(projectId),
            result => new ProjectResult(result.Id, result.Title, result.Description,
                result.Status, result.OwningEntityId?.ToString() ?? "", result.CreatedAtUtc), cancellationToken);

    /// <summary>
    ///     Updates editable project details such as its name, description, visibility or course
    ///     link.
    /// <para>VI: Cập nhật tên, mô tả, phạm vi hiển thị hoặc liên kết khóa học của dự án.</para>
    /// </summary>
    [HttpPatch("projects/{projectId:guid}")]
    [EndpointSummary("Update project / Cập nhật dự án")]
    public async Task<ActionResult<ApiResult<ProjectResult>>> UpdateProject(
        Guid projectId, [FromBody] ProjectApiRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new UpdateProjectCommand(projectId, request.Name, request.Description), cancellationToken);
        if (!result.IsSuccess)
            return StatusCode(GetStatusCode(result.Status), new ApiResult<ProjectResult>(
                false, result.Status.ToString().ToLowerInvariant(), result.Message, null));
        return await GetProject(projectId, cancellationToken);
    }

    /// <summary>
    ///     Pauses an active project while preserving members and progress.
    /// <para>VI: Tạm dừng dự án đang hoạt động nhưng giữ nguyên thành viên và tiến độ.</para>
    /// </summary>
    [HttpPost("projects/{projectId:guid}/pause")]
    [EndpointSummary("Pause project / Tạm dừng dự án")]
    public async Task<ActionResult<ApiResult<OperationResult>>> PauseProject(
        Guid projectId,
        CancellationToken cancellationToken) =>
        await Execute(new ProjectStatusCommand(projectId, ProjectStatus.Paused, false, null),
            (success, message) => new OperationResult(projectId, success ? "success" : "failed", message), cancellationToken);

    /// <summary>
    ///     Resumes a paused project.
    /// <para>VI: Tiếp tục dự án đang tạm dừng.</para>
    /// </summary>
    [HttpPost("projects/{projectId:guid}/resume")]
    [EndpointSummary("Resume project / Tiếp tục dự án")]
    public async Task<ActionResult<ApiResult<OperationResult>>> ResumeProject(
        Guid projectId,
        CancellationToken cancellationToken) =>
        await Execute(new ProjectStatusCommand(projectId, ProjectStatus.InProgress, false, null),
            (success, message) => new OperationResult(projectId, success ? "success" : "failed", message), cancellationToken);

    /// <summary>
    ///     Marks a project complete and closes its active work items.
    /// <para>VI: Đánh dấu dự án hoàn tất và đóng các công việc đang hoạt động.</para>
    /// </summary>
    [HttpPost("projects/{projectId:guid}/complete")]
    [EndpointSummary("Complete project / Hoàn tất dự án")]
    public async Task<ActionResult<ApiResult<OperationResult>>> CompleteProject(
        Guid projectId,
        CancellationToken cancellationToken) =>
        await Execute(new ProjectStatusCommand(projectId, ProjectStatus.Completed, false, null),
            (success, message) => new OperationResult(projectId, success ? "success" : "failed", message), cancellationToken);

    /// <summary>
    ///     Cancels a project and records the supplied reason.
    /// <para>VI: Hủy dự án và lưu lý do được cung cấp.</para>
    /// </summary>
    [HttpPost("projects/{projectId:guid}/cancel")]
    [EndpointSummary("Cancel project / Hủy dự án")]
    public async Task<ActionResult<ApiResult<OperationResult>>> CancelProject(
        Guid projectId, [FromBody] OrganizationDecisionRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new ProjectStatusCommand(projectId, ProjectStatus.Cancelled, false, request.Reason),
            (success, message) => new OperationResult(projectId, success ? "success" : "failed", message), cancellationToken);

    /// <summary>
    ///     Allows an administrator to pause a project regardless of its owner.
    /// <para>VI: Cho phép quản trị viên tạm dừng dự án bất kể ai là chủ sở hữu.</para>
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("admin/projects/{projectId:guid}/force-pause")]
    [EndpointSummary("Force pause project / Buộc tạm dừng dự án")]
    public async Task<ActionResult<ApiResult<OperationResult>>> ForcePauseProject(
        Guid projectId, CancellationToken cancellationToken) =>
        await Execute(new ProjectStatusCommand(projectId, ProjectStatus.Paused, true, "Admin moderation"),
            (success, message) => new OperationResult(projectId, success ? "success" : "failed", message),
            cancellationToken);

    /// <summary>
    ///     Allows an administrator to cancel a project and records the moderation reason.
    /// <para>VI: Cho phép quản trị viên hủy dự án và lưu lý do kiểm duyệt.</para>
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("admin/projects/{projectId:guid}/force-cancel")]
    [EndpointSummary("Force cancel project / Buộc hủy dự án")]
    public async Task<ActionResult<ApiResult<OperationResult>>> ForceCancelProject(
        Guid projectId, [FromBody] OrganizationDecisionRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new ProjectStatusCommand(projectId, ProjectStatus.Cancelled, true, request.Reason),
            (success, message) => new OperationResult(projectId, success ? "success" : "failed", message),
            cancellationToken);

    /// <summary>
    ///     Lists members and their project roles.
    /// <para>VI: Liệt kê thành viên và vai trò của họ trong dự án.</para>
    /// </summary>
    [HttpGet("projects/{projectId:guid}/members")]
    [EndpointSummary("List project members / Liệt kê thành viên dự án")]
    public async Task<ActionResult<ApiResult<PageResult<ProjectMemberResult>>>> ListProjectMembers(
        Guid projectId,
        CancellationToken cancellationToken) =>
        Execute<ProjectMemberPageDto, PageResult<ProjectMemberResult>>(new ListProjectMembersQuery(projectId, null, 1, 100),
            result => new PageResult<ProjectMemberResult>(
                result.Items.Select(item => new ProjectMemberResult(item.AccountId, item.DisplayName,
                    item.Role, item.IsActive ? "Active" : "Inactive")).ToArray(), 1, result.Items.Count, result.Items.Count),
            cancellationToken);

    /// <summary>
    ///     Adds or invites a member to a project with the requested role.
    /// <para>VI: Thêm hoặc mời thành viên vào dự án với vai trò được yêu cầu.</para>
    /// </summary>
    [HttpPost("projects/{projectId:guid}/members")]
    [EndpointSummary("Add project member / Thêm thành viên dự án")]
    public async Task<ActionResult<ApiResult<ProjectMemberResult>>> AddProjectMember(
        Guid projectId, [FromBody] ProjectApiMemberRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(
            new AddProjectMemberCommand(projectId, request.UserId, request.Role),
            cancellationToken);
        return StatusCode(GetStatusCode(result.Status), new ApiResult<ProjectMemberResult>(
            result.IsSuccess,
            result.Status.ToString().ToLowerInvariant(),
            result.Message,
            result.IsSuccess
                ? new ProjectMemberResult(request.UserId, request.UserId.ToString(), request.Role, "Active")
                : null));
    }

    /// <summary>
    ///     Changes one member's project role.
    /// <para>VI: Thay đổi vai trò dự án của một thành viên.</para>
    /// </summary>
    [HttpPatch("projects/{projectId:guid}/members/{memberId:guid}/role")]
    [EndpointSummary("Change project member role / Đổi vai trò thành viên dự án")]
    public async Task<ActionResult<ApiResult<ProjectMemberResult>>> ChangeProjectMemberRole(
        Guid projectId, Guid memberId, [FromBody] ProjectApiMemberRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(
            new ChangeProjectMemberRoleCommand(projectId, memberId, request.Role), cancellationToken);
        return StatusCode(GetStatusCode(result.Status), new ApiResult<ProjectMemberResult>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message,
            result.IsSuccess
                ? new ProjectMemberResult(memberId, memberId.ToString(), request.Role, "Active")
                : null));
    }

    /// <summary>
    ///     Allows a project member to leave a project voluntarily.
    /// <para>VI: Cho phép thành viên tự rời khỏi dự án.</para>
    /// </summary>
    [HttpPost("projects/{projectId:guid}/members/{memberId:guid}/leave")]
    [EndpointSummary("Leave project / Rời dự án")]
    public async Task<ActionResult<ApiResult<OperationResult>>> LeaveProject(
        Guid projectId, Guid memberId,
        CancellationToken cancellationToken) =>
        await Execute(new LeaveProjectCommand(projectId, memberId),
            (success, message) => new OperationResult(memberId, success ? "success" : "failed", message), cancellationToken);

    /// <summary>
    ///     Allows an administrator to remove a member and record a moderation reason.
    /// <para>VI: Cho phép quản trị viên xóa thành viên và lưu lý do kiểm duyệt.</para>
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("admin/projects/{projectId:guid}/members/{memberId:guid}/remove")]
    [EndpointSummary("Force remove project member / Buộc xóa thành viên dự án")]
    public async Task<ActionResult<ApiResult<OperationResult>>> ForceRemoveProjectMember(
        Guid projectId, Guid memberId, [FromBody] OrganizationDecisionRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new ForceRemoveProjectMemberCommand(projectId, memberId, request.Reason),
            (success, message) => new OperationResult(memberId, success ? "success" : "failed", message),
            cancellationToken);

    /// <summary>
    ///     Returns milestone progress and completion details shown on the project dashboard.
    /// <para>VI: Trả về tiến độ và mức hoàn thành các cột mốc trên bảng điều khiển dự án.</para>
    /// </summary>
    [HttpGet("projects/{projectId:guid}/progress")]
    [EndpointSummary("Get project progress / Lấy tiến độ dự án")]
    public async Task<ActionResult<ApiResult<ProjectProgressResult>>> GetProjectProgress(
        Guid projectId,
        CancellationToken cancellationToken) =>
        await Execute(new GetProjectProgressQuery(projectId),
            result => new ProjectProgressResult(result.ProjectId, result.ProgressPercent,
                result.Milestones.Select(item => new ProjectMilestoneResult(item.Id, item.Title,
                    item.DueAtUtc.HasValue ? DateOnly.FromDateTime(item.DueAtUtc.Value.UtcDateTime) : DateOnly.FromDateTime(DateTime.UtcNow),
                    item.ProgressPercent == 100 ? "Completed" : "InProgress", item.ProgressPercent)).ToArray()),
            cancellationToken);

    /// <summary>
    ///     Creates a milestone with its due date. Non-empty descriptions are unsupported by the
    ///     current project model.
    /// <para>VI: Tạo cột mốc cùng hạn hoàn thành. Mô hình dự án hiện tại chưa hỗ trợ mô tả.</para>
    /// </summary>
    [HttpPost("projects/{projectId:guid}/milestones")]
    [EndpointSummary("Create project milestone / Tạo cột mốc dự án")]
    public async Task<ActionResult<ApiResult<ProjectMilestoneResult>>> CreateMilestone(
        Guid projectId, [FromBody] ProjectMilestoneRequest request,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.Description))
            return UnsupportedMilestoneDescription();

        var result = await Mediator.Send(new CreateProjectMilestoneCommand(projectId,
            new CreateProjectMilestoneRequest(request.Name,
                new DateTimeOffset(request.DueDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)))),
            cancellationToken);
        if (!result.IsSuccess)
            return StatusCode(GetStatusCode(result.Status), new ApiResult<ProjectMilestoneResult>(
                false, result.Status.ToString().ToLowerInvariant(), result.Message, null));

        return await GetMilestoneResult(projectId, result.Data, request.DueDate, result.Message,
            cancellationToken);
    }

    /// <summary>
    ///     Updates a milestone's name and due date. Non-empty descriptions are unsupported by the
    ///     current project model.
    /// <para>VI: Cập nhật tên và hạn hoàn thành. Mô hình dự án hiện tại chưa hỗ trợ mô tả.</para>
    /// </summary>
    [HttpPatch("projects/{projectId:guid}/milestones/{milestoneId:guid}")]
    [EndpointSummary("Update project milestone / Cập nhật cột mốc dự án")]
    public async Task<ActionResult<ApiResult<ProjectMilestoneResult>>> UpdateMilestone(
        Guid projectId, Guid milestoneId, [FromBody] ProjectMilestoneRequest request,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.Description))
            return UnsupportedMilestoneDescription();

        var result = await Mediator.Send(new UpdateProjectMilestoneCommand(projectId, milestoneId,
            new UpdateProjectMilestoneRequest(request.Name,
                new DateTimeOffset(request.DueDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)))),
            cancellationToken);
        if (!result.IsSuccess)
            return StatusCode(GetStatusCode(result.Status), new ApiResult<ProjectMilestoneResult>(
                false, result.Status.ToString().ToLowerInvariant(), result.Message, null));

        return await GetMilestoneResult(projectId, milestoneId, request.DueDate, result.Message,
            cancellationToken);
    }

    /// <summary>
    ///     Deletes a milestone from the project plan.
    /// <para>VI: Xóa cột mốc khỏi kế hoạch dự án.</para>
    /// </summary>
    [HttpDelete("projects/{projectId:guid}/milestones/{milestoneId:guid}")]
    [EndpointSummary("Delete project milestone / Xóa cột mốc dự án")]
    public async Task<ActionResult<ApiResult<OperationResult>>> DeleteMilestone(
        Guid projectId, Guid milestoneId, CancellationToken cancellationToken) =>
        await Execute(new DeleteProjectMilestoneCommand(projectId, milestoneId),
            (success, message) => new OperationResult(milestoneId, success ? "success" : "failed", message),
            cancellationToken);

    /// <summary>
    ///     Creates a task in the project plan and optionally assigns it to a member.
    /// <para>VI: Tạo công việc trong kế hoạch dự án và tùy chọn giao cho thành viên.</para>
    /// </summary>
    [HttpPost("projects/{projectId:guid}/tasks")]
    [EndpointSummary("Create project task / Tạo công việc dự án")]
    public async Task<ActionResult<ApiResult<ProjectTaskResult>>> CreateTask(
        Guid projectId, [FromBody] ProjectTaskRequest request, CancellationToken cancellationToken) =>
        await Execute(new CreateProjectTaskCommand(projectId, request), result => result, cancellationToken);

    /// <summary>
    ///     Updates a task's status, assignee, title or due date.
    /// <para>VI: Cập nhật trạng thái, người phụ trách, tiêu đề hoặc hạn hoàn thành của công
    ///     việc.</para>
    /// </summary>
    [HttpPatch("projects/{projectId:guid}/tasks/{taskId:guid}")]
    [EndpointSummary("Update project task / Cập nhật công việc dự án")]
    public async Task<ActionResult<ApiResult<ProjectTaskResult>>> UpdateTask(
        Guid projectId, Guid taskId, [FromBody] ProjectTaskRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new UpdateProjectTaskCommand(projectId, taskId, request), result => result, cancellationToken);

    /// <summary>
    ///     Creates a source repository for project files and version history.
    /// <para>VI: Tạo kho lưu trữ mã nguồn cho tệp và lịch sử phiên bản của dự án.</para>
    /// </summary>
    [HttpPost("projects/{projectId:guid}/repository")]
    [EndpointSummary("Create project repository / Tạo kho dự án")]
    public async Task<ActionResult<ApiResult<OperationResult>>> CreateRepository(
        Guid projectId, [FromBody] CreateProjectRepositoryRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new CreateProjectRepositoryCommand(projectId, request),
            repositoryId => new OperationResult(repositoryId, "success", "Đã tạo kho dự án."),
            cancellationToken);

    /// <summary>
    ///     Returns the project repository location and storage metadata.
    /// <para>VI: Trả về vị trí kho dự án và thông tin lưu trữ.</para>
    /// </summary>
    [HttpGet("projects/{projectId:guid}/repository")]
    [EndpointSummary("Get project repository / Lấy kho dự án")]
    public async Task<ActionResult<ApiResult<ProjectRepositoryDto>>> GetRepository(
        Guid projectId, CancellationToken cancellationToken) =>
        await Execute(new GetProjectRepositoryQuery(projectId), result => result, cancellationToken);

    /// <summary>
    ///     Lists source environments configured for the project.
    /// <para>VI: Liệt kê các môi trường mã nguồn đã cấu hình cho dự án.</para>
    /// </summary>
    [HttpGet("projects/{projectId:guid}/environments")]
    [EndpointSummary("List project environments / Liệt kê môi trường dự án")]
    public async Task<ActionResult<ApiResult<PageResult<ProjectEnvironmentDto>>>> ListEnvironments(
        Guid projectId, CancellationToken cancellationToken) =>
        await Execute(new GetProjectRepositoryQuery(projectId), result =>
        {
            var environments = result.Environments.ToArray();
            return new PageResult<ProjectEnvironmentDto>(
                environments, 1, Math.Max(1, environments.Length), environments.Length);
        }, cancellationToken);

    /// <summary>
    ///     Creates a source environment and connects its repository path and branch to the
    ///     project.
    /// <para>VI: Tạo môi trường mã nguồn và liên kết đường dẫn kho cùng nhánh với dự án.</para>
    /// </summary>
    [HttpPost("projects/{projectId:guid}/environments")]
    [EndpointSummary("Create project environment / Tạo môi trường dự án")]
    public async Task<ActionResult<ApiResult<ProjectEnvironmentResult>>> CreateEnvironment(
        Guid projectId, [FromBody] ProjectEnvironmentRequest request, CancellationToken cancellationToken) =>
        await Execute(new CreateProjectEnvironmentCommand(projectId, request), result => result, cancellationToken);

    /// <summary>
    ///     Updates the branch or repository path for a project source environment.
    /// <para>VI: Cập nhật nhánh hoặc đường dẫn kho của môi trường mã nguồn dự án.</para>
    /// </summary>
    [HttpPatch("projects/{projectId:guid}/environments/{environmentId:guid}")]
    [EndpointSummary("Update project environment / Cập nhật môi trường dự án")]
    public async Task<ActionResult<ApiResult<ProjectEnvironmentResult>>> UpdateEnvironment(
        Guid projectId, Guid environmentId, [FromBody] ProjectEnvironmentRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new UpdateProjectEnvironmentCommand(projectId, environmentId, request),
            result => result, cancellationToken);

    /// <summary>
    ///     Removes a source environment from the project.
    /// <para>VI: Xóa một môi trường mã nguồn khỏi dự án.</para>
    /// </summary>
    [HttpDelete("projects/{projectId:guid}/environments/{environmentId:guid}")]
    [EndpointSummary("Delete project environment / Xóa môi trường dự án")]
    public async Task<ActionResult<ApiResult<OperationResult>>> DeleteEnvironment(
        Guid projectId, Guid environmentId, CancellationToken cancellationToken) =>
        await Execute(new DeleteProjectEnvironmentCommand(projectId, environmentId),
            (success, message) => new OperationResult(environmentId,
                success ? "success" : "failed", message), cancellationToken);

    /// <summary>
    ///     Saves a file version so collaborators can review project source changes.
    /// <para>VI: Lưu phiên bản tệp để cộng tác viên xem lại thay đổi mã nguồn dự án.</para>
    /// </summary>
    [HttpPost("projects/{projectId:guid}/repository/file-versions")]
    [EndpointSummary("Save project file version / Lưu phiên bản tệp dự án")]
    public async Task<ActionResult<ApiResult<ProjectFileVersionResult>>> SaveFileVersion(
        Guid projectId, [FromQuery] string environment, [FromBody] ProjectFileVersionRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new SaveStorageFileVersionCommand(projectId, environment,
                new SaveStorageFileVersionRequest(request.Path, request.StorageReference,
                    request.Version, request.ChangeSummary)),
            result => new ProjectFileVersionResult(result.Id, result.TargetPath,
                result.Version, result.UploadedBy,
                new DateTimeOffset(DateTime.SpecifyKind(result.UploadedAt, DateTimeKind.Utc))),
            cancellationToken);

    /// <summary>
    ///     Lists version history for a project file.
    /// <para>VI: Liệt kê lịch sử phiên bản của tệp dự án.</para>
    /// </summary>
    [HttpGet("projects/{projectId:guid}/repository/file-versions")]
    [EndpointSummary("List project file versions / Liệt kê phiên bản tệp dự án")]
    public async Task<ActionResult<ApiResult<PageResult<ProjectFileVersionResult>>>> ListFileVersions(
        Guid projectId, [FromQuery] string? path, [FromQuery] string environment = "Dev",
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default) =>
        await Execute(new ListStorageFileVersionsQuery(projectId, environment, page, pageSize, path),
            result => new PageResult<ProjectFileVersionResult>(
                result.Items.Select(item => new ProjectFileVersionResult(item.Id, item.TargetPath,
                    item.Version, item.UploadedBy,
                    new DateTimeOffset(DateTime.SpecifyKind(item.UploadedAt, DateTimeKind.Utc))))
                    .ToArray(),
                result.Page, result.PageSize, result.TotalCount), cancellationToken);

    /// <summary>
    ///     Invites a collaborator by email and assigns the requested project role.
    /// <para>VI: Mời cộng tác viên qua email và gán vai trò dự án được yêu cầu.</para>
    /// </summary>
    [HttpPost("projects/{projectId:guid}/invitations")]
    [EndpointSummary("Invite project collaborator / Mời cộng tác viên dự án")]
    public async Task<ActionResult<ApiResult<OperationResult>>> InviteCollaborator(
        Guid projectId, [FromBody] ProjectInvitationRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new InviteProjectCollaboratorCommand(projectId, request),
            id => new OperationResult(id, "success", "Đã gửi lời mời cộng tác."),
            cancellationToken);

    /// <summary>
    ///     Accepts a project invitation and creates the user's project membership.
    /// <para>VI: Chấp nhận lời mời dự án và tạo tư cách thành viên cho người dùng.</para>
    /// </summary>
    [HttpPost("project-invitations/{invitationToken}/accept")]
    [EndpointSummary("Accept project invitation / Chấp nhận lời mời dự án")]
    public async Task<ActionResult<ApiResult<ProjectMemberResult>>> AcceptInvitation(
        string invitationToken, CancellationToken cancellationToken) =>
        await Execute(new AcceptProjectInvitationCommand(invitationToken), result => result, cancellationToken);

    /// <summary>
    ///     Registers a client workspace so project files can be synchronized to the API.
    /// <para>VI: Đăng ký workspace phía ứng dụng để đồng bộ tệp dự án với API.</para>
    /// </summary>
    [HttpPost("projects/{projectId:guid}/repository/workspaces")]
    [EndpointSummary("Register project workspace / Đăng ký workspace dự án")]
    public async Task<ActionResult<ApiResult<ProjectWorkspaceDto>>> RegisterWorkspace(
        Guid projectId, [FromBody] ProjectWorkspaceRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new RegisterProjectWorkspaceCommand(projectId,
                new RegisterProjectWorkspaceRequest(request.Name, request.Environment)),
            result => result, cancellationToken);

    /// <summary>
    ///     Returns the latest repository snapshot for a registered workspace.
    /// <para>VI: Trả về ảnh chụp kho mã mới nhất cho workspace đã đăng ký.</para>
    /// </summary>
    [HttpPost("projects/{projectId:guid}/repository/workspaces/{workspaceId:guid}/pull")]
    [EndpointSummary("Pull project workspace snapshot / Tải ảnh chụp workspace dự án")]
    public async Task<ActionResult<ApiResult<ProjectWorkspaceSnapshotDto>>> PullWorkspace(
        Guid projectId, Guid workspaceId, CancellationToken cancellationToken) =>
        await Execute(new PullProjectWorkspaceCommand(projectId, workspaceId),
            result => result, cancellationToken);

    /// <summary>
    ///     Lists source revisions submitted to the project repository.
    /// <para>VI: Liệt kê các bản sửa đổi mã nguồn đã gửi lên kho dự án.</para>
    /// </summary>
    [HttpGet("projects/{projectId:guid}/repository/revisions")]
    [EndpointSummary("List project revisions / Liệt kê bản sửa đổi dự án")]
    public async Task<ActionResult<ApiResult<PageResult<ProjectRevisionDto>>>> ListRevisions(
        Guid projectId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        await Execute(new ListProjectRevisionsQuery(projectId, page, pageSize),
            result => new PageResult<ProjectRevisionDto>(
                result.Items.ToArray(), result.Page, result.PageSize, result.TotalCount), cancellationToken);

    /// <summary>
    ///     Submits revision metadata for review by a project member or teacher.
    /// <para>VI: Gửi thông tin bản sửa đổi để thành viên dự án hoặc giáo viên xem xét.</para>
    /// </summary>
    [HttpPost("projects/{projectId:guid}/repository/revisions")]
    [EndpointSummary("Submit project revision / Gửi bản sửa đổi dự án")]
    public async Task<ActionResult<ApiResult<ProjectRevisionResult>>> SubmitRevision(
        Guid projectId, [FromBody] ProjectRevisionRequest request, CancellationToken cancellationToken)
    {
        var pushed = await Mediator.Send(new PushProjectRevisionCommand(projectId,
            new PushProjectRevisionRequest(request.WorkspaceId, request.BaseRevisionId,
                request.Message, request.Files)), cancellationToken);
        if (!pushed.IsSuccess)
            return StatusCode(GetStatusCode(pushed.Status), new ApiResult<ProjectRevisionResult>(
                false, pushed.Status.ToString().ToLowerInvariant(), pushed.Message, null));

        var revisionId = pushed.Data;
        var revision = await Mediator.Send(
            new GetProjectRevisionQuery(projectId, revisionId), cancellationToken);
        if (!revision.IsSuccess || revision.Data is null)
            return StatusCode(GetStatusCode(revision.Status), new ApiResult<ProjectRevisionResult>(
                false, revision.Status.ToString().ToLowerInvariant(), revision.Message, null));
        return StatusCode(StatusCodes.Status201Created, new ApiResult<ProjectRevisionResult>(
            true, "success", pushed.Message,
            new ProjectRevisionResult(revision.Data.Id, revision.Data.ManifestHash,
                revision.Data.AuthorAccountId.ToString(), "Submitted", revision.Data.CreatedAtUtc)));
    }

    /// <summary>
    ///     Reviews a submitted revision and records approval or requested changes.
    /// <para>VI: Đánh giá bản sửa đổi đã gửi và ghi nhận phê duyệt hoặc yêu cầu chỉnh sửa.</para>
    /// </summary>
    [HttpPost("projects/{projectId:guid}/repository/revisions/{revisionId:guid}/reviews")]
    [EndpointSummary("Review project revision / Đánh giá bản sửa đổi dự án")]
    public async Task<ActionResult<ApiResult<OperationResult>>> ReviewRevision(
        Guid projectId, Guid revisionId, [FromBody] ProjectRevisionReviewRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new ReviewProjectRevisionCommand(projectId, revisionId,
                new TaskMind.ApplicationLayer.Features.Projects.ReviewProjectRevisionRequest(
                    request.Approved ? "Approved" : "Rejected", request.Comment)),
            (success, message) => new OperationResult(revisionId, success ? "success" : "failed", message),
            cancellationToken);

    /// <summary>
    ///     Lists promotion history for revisions deployed to project environments.
    /// <para>VI: Liệt kê lịch sử phát hành bản sửa đổi lên các môi trường dự án.</para>
    /// </summary>
    [HttpGet("projects/{projectId:guid}/repository/promotions")]
    [EndpointSummary("List project revision promotions / Liệt kê lịch sử phát hành bản sửa đổi")]
    public async Task<ActionResult<ApiResult<PageResult<RevisionPromotionDto>>>> ListPromotions(
        Guid projectId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        await Execute(new ListRevisionPromotionsQuery(projectId, page, pageSize),
            result => new PageResult<RevisionPromotionDto>(
                result.Items.ToArray(), result.Page, result.PageSize, result.TotalCount), cancellationToken);

    /// <summary>
    ///     Promotes an approved revision to a project environment.
    /// <para>VI: Phát hành bản sửa đổi đã duyệt lên môi trường dự án.</para>
    /// </summary>
    [HttpPost("projects/{projectId:guid}/repository/promote")]
    [EndpointSummary("Promote project revision / Phát hành bản sửa đổi dự án")]
    public async Task<ActionResult<ApiResult<OperationResult>>> PromoteRevision(
        Guid projectId, [FromBody] ProjectPromotionRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new PromoteProjectRevisionCommand(projectId,
                new PromoteProjectRevisionRequest(request.RevisionId, request.TargetEnvironment)),
            (success, message) => new OperationResult(request.RevisionId,
                success ? "success" : "failed", message), cancellationToken);

    /// <summary>
    ///     Adds a requirement to a milestone so project progress can be tracked at finer
    ///     detail.
    /// <para>VI: Thêm yêu cầu vào cột mốc để theo dõi tiến độ dự án chi tiết hơn.</para>
    /// </summary>
    [HttpPost("projects/{projectId:guid}/milestones/{milestoneId:guid}/requirements")]
    [EndpointSummary("Add milestone requirement / Thêm yêu cầu cột mốc")]
    public async Task<ActionResult<ApiResult<ProjectApiMilestoneRequirementRequest>>> AddMilestoneRequirement(
        Guid projectId, Guid milestoneId, [FromBody] ProjectApiMilestoneRequirementRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new AddProjectMilestoneRequirementCommand(projectId, milestoneId,
                new AddProjectMilestoneRequirementRequest(request.Title, 1, null, request.IsComplete)),
            _ => request, cancellationToken);

    /// <summary>
    ///     Removes a requirement from a project milestone.
    /// <para>VI: Xóa yêu cầu khỏi cột mốc dự án.</para>
    /// </summary>
    [HttpDelete("projects/{projectId:guid}/milestones/{milestoneId:guid}/requirements/{requirementId:guid}")]
    [EndpointSummary("Remove milestone requirement / Xóa yêu cầu cột mốc")]
    public async Task<ActionResult<ApiResult<OperationResult>>> RemoveMilestoneRequirement(
        Guid projectId, Guid milestoneId, Guid requirementId, CancellationToken cancellationToken) =>
        await Execute(new RemoveProjectMilestoneRequirementCommand(projectId, milestoneId, requirementId),
            (success, message) => new OperationResult(requirementId, success ? "success" : "failed", message),
            cancellationToken);

    /// <summary>
    ///     Updates whether a milestone requirement has been completed.
    /// <para>VI: Cập nhật trạng thái hoàn thành của yêu cầu trong cột mốc.</para>
    /// </summary>
    [HttpPatch("projects/{projectId:guid}/milestones/{milestoneId:guid}/requirements/{requirementId:guid}/completion")]
    [EndpointSummary("Set milestone requirement completion / Cập nhật hoàn thành yêu cầu cột mốc")]
    public async Task<ActionResult<ApiResult<ProjectApiMilestoneRequirementRequest>>> SetMilestoneRequirementCompletion(
        Guid projectId, Guid milestoneId, Guid requirementId,
        [FromBody] ProjectApiMilestoneRequirementRequest request, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new SetProjectMilestoneRequirementCompletionCommand(
            projectId, milestoneId, requirementId, request.IsComplete), cancellationToken);
        return StatusCode(GetStatusCode(result.Status), new ApiResult<ProjectApiMilestoneRequirementRequest>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message,
            result.IsSuccess ? request : null));
    }

    /// <summary>
    ///     Links a project to a course so teachers and students can access shared work.
    /// <para>VI: Liên kết dự án với khóa học để giáo viên và học viên truy cập công việc
    ///     chung.</para>
    /// </summary>
    [HttpPost("projects/{projectId:guid}/course-links")]
    [EndpointSummary("Link project to course / Liên kết dự án với khóa học")]
    public async Task<ActionResult<ApiResult<OperationResult>>> LinkCourse(
        Guid projectId, [FromBody] TaskMind.ApplicationLayer.Models.Projects.ProjectCourseLinkRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new LinkCourseCommand(projectId, request.CourseId),
            (success, message) => new OperationResult(projectId, success ? "success" : "failed", message),
            cancellationToken);

    /// <summary>
    ///     Removes the association between a project and a course.
    /// <para>VI: Gỡ liên kết giữa dự án và khóa học.</para>
    /// </summary>
    [HttpDelete("projects/{projectId:guid}/course-links/{courseId:guid}")]
    [EndpointSummary("Unlink project from course / Gỡ liên kết dự án khỏi khóa học")]
    public async Task<ActionResult<ApiResult<OperationResult>>> UnlinkCourse(
        Guid projectId, Guid courseId, CancellationToken cancellationToken) =>
        await Execute(new UnlinkCourseCommand(projectId, courseId),
            (success, message) => new OperationResult(projectId, success ? "success" : "failed", message),
            cancellationToken);

    private async Task<ActionResult<ApiResult<ProjectMilestoneResult>>> GetMilestoneResult(
        Guid projectId, Guid milestoneId, DateOnly requestedDueDate, string message,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GetProjectProgressQuery(projectId), cancellationToken);
        if (!result.IsSuccess || result.Data is null)
            return StatusCode(GetStatusCode(result.Status), new ApiResult<ProjectMilestoneResult>(
                false, result.Status.ToString().ToLowerInvariant(), result.Message, null));

        var milestone = result.Data.Milestones.SingleOrDefault(item => item.Id == milestoneId);
        if (milestone is null)
            return NotFound(new ApiResult<ProjectMilestoneResult>(
                false, "not_found", "Không tìm thấy cột mốc dự án.", null));

        return Ok(new ApiResult<ProjectMilestoneResult>(true, "success", message,
            new ProjectMilestoneResult(milestone.Id, milestone.Title,
                milestone.DueAtUtc.HasValue
                    ? DateOnly.FromDateTime(milestone.DueAtUtc.Value.UtcDateTime)
                    : requestedDueDate,
                milestone.ProgressPercent == 100 ? "Completed" : "InProgress",
                milestone.ProgressPercent)));
    }

    private ActionResult<ApiResult<ProjectMilestoneResult>> UnsupportedMilestoneDescription() =>
        BadRequest(new ApiResult<ProjectMilestoneResult>(false, "failed",
            "Milestone descriptions are not supported by the current project model.", null));
}
