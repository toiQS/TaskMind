using MediatR;
using Microsoft.AspNetCore.Mvc;
using TaskMind.ApplicationLayers.Features.Services.Projects;

namespace TaskMind.APIs.Controllers;

/// <summary>Quản lý dự án cá nhân, dự án công ty và các tài nguyên cộng tác liên quan.</summary>
public sealed class ProjectsController(IMediator mediator) : ApiScaffoldControllerBase(mediator)
{
    /// <summary>List projects / Liệt kê dự án</summary>
    [HttpGet("projects")]
    [EndpointSummary("List projects / Liệt kê dự án")]
    public async Task<ActionResult<ApiResult<IReadOnlyList<ProjectSummary>>>> ListProjects(
        CancellationToken cancellationToken)
    {
        return await Execute(new ListMyProjectsQuery(), projects => projects, cancellationToken);
    }

    /// <summary>Create personal project / Tạo dự án cá nhân</summary>
    [HttpPost("projects/personal")]
    [EndpointSummary("Create personal project / Tạo dự án cá nhân")]
    public async Task<ActionResult<ApiResult<ProjectSummary>>> CreatePersonalProject(
        [FromBody] CreatePersonalProjectRequest request, CancellationToken cancellationToken)
    {
        return await Execute(new CreatePersonalProjectCommand(request.Title, request.Description),
            project => project, cancellationToken);
    }

    /// <summary>Get personal project / Lấy dự án cá nhân</summary>
    [HttpGet("projects/personal/{projectId:guid}")]
    [EndpointSummary("Get personal project / Lấy dự án cá nhân")]
    public async Task<ActionResult<ApiResult<ProjectSummary>>> GetPersonalProject(
        Guid projectId, CancellationToken cancellationToken)
    {
        return await Execute(new GetPersonalProjectQuery(projectId), project => project, cancellationToken);
    }

    /// <summary>Create company project / Tạo dự án công ty</summary>
    [HttpPost("companies/{companyId:guid}/projects")]
    [EndpointSummary("Create company project / Tạo dự án công ty")]
    public async Task<ActionResult<ApiResult<ProjectSummary>>> CreateCompanyProject(
        Guid companyId, [FromBody] CreateCompanyProjectRequest request, CancellationToken cancellationToken)
    {
        return await Execute(new CreateCompanyProjectCommand(companyId, request.Title, request.Description),
            project => project, cancellationToken);
    }

    /// <summary>Get company project / Lấy dự án công ty</summary>
    [HttpGet("companies/{companyId:guid}/projects/{companyProjectId:guid}")]
    [EndpointSummary("Get company project / Lấy dự án công ty")]
    public async Task<ActionResult<ApiResult<ProjectSummary>>> GetCompanyProject(
        Guid companyId, Guid companyProjectId, CancellationToken cancellationToken)
    {
        return await Execute(new GetCompanyProjectQuery(companyId, companyProjectId), project => project, cancellationToken);
    }

    /// <summary>Update company project / Cập nhật dự án công ty</summary>
    [HttpPatch("companies/{companyId:guid}/projects/{companyProjectId:guid}")]
    [EndpointSummary("Update company project / Cập nhật dự án công ty")]
    public async Task<ActionResult<ApiResult<ProjectSummary>>> UpdateCompanyProject(
        Guid companyId, Guid companyProjectId, [FromBody] UpdateCompanyProjectRequest request,
        CancellationToken cancellationToken)
    {
        return await Execute(new UpdateCompanyProjectCommand(companyId, companyProjectId, request.Title, request.Description),
            project => project, cancellationToken);
    }

    /// <summary>Change personal project status / Đổi trạng thái dự án cá nhân</summary>
    [HttpPatch("projects/personal/{projectId:guid}/status")]
    [EndpointSummary("Change personal project status / Đổi trạng thái dự án cá nhân")]
    public async Task<ActionResult<ApiResult<ProjectSummary>>> ChangePersonalProjectStatus(
        Guid projectId, [FromBody] ChangeProjectStatusRequest request, CancellationToken cancellationToken)
    {
        return await Execute(new ChangePersonalProjectStatusCommand(projectId, request.Status),
            project => project, cancellationToken);
    }

    /// <summary>Change company project status / Đổi trạng thái dự án công ty</summary>
    [HttpPatch("companies/{companyId:guid}/projects/{companyProjectId:guid}/status")]
    [EndpointSummary("Change company project status / Đổi trạng thái dự án công ty")]
    public async Task<ActionResult<ApiResult<ProjectSummary>>> ChangeCompanyProjectStatus(
        Guid companyId, Guid companyProjectId, [FromBody] ChangeProjectStatusRequest request,
        CancellationToken cancellationToken)
    {
        return await Execute(new ChangeCompanyProjectStatusCommand(companyId, companyProjectId, request.Status),
            project => project, cancellationToken);
    }

    /// <summary>List personal project members / Liệt kê thành viên dự án cá nhân</summary>
    [HttpGet("projects/personal/{projectId:guid}/members")]
    [EndpointSummary("List personal project members / Liệt kê thành viên dự án cá nhân")]
    public async Task<ActionResult<ApiResult<IReadOnlyList<PersonalProjectMemberInfo>>>> ListPersonalProjectMembers(
        Guid projectId, CancellationToken cancellationToken)
    {
        return await Execute(new ListPersonalProjectMembersQuery(projectId), members => members, cancellationToken);
    }

    /// <summary>Invite personal project member / Mời thành viên dự án cá nhân</summary>
    [HttpPost("projects/personal/{projectId:guid}/members")]
    [EndpointSummary("Invite personal project member / Mời thành viên dự án cá nhân")]
    public async Task<ActionResult<ApiResult<PersonalProjectMemberInfo>>> InvitePersonalProjectMember(
        Guid projectId, [FromBody] InvitePersonalProjectMemberRequest request,
        CancellationToken cancellationToken)
    {
        return await Execute(new InvitePersonalProjectMemberCommand(projectId, request.UserId),
            member => member, cancellationToken);
    }

    /// <summary>Respond to personal project invitation / Phản hồi lời mời dự án cá nhân</summary>
    [HttpPost("projects/personal/{projectId:guid}/invitations/response")]
    [EndpointSummary("Respond to personal project invitation / Phản hồi lời mời dự án cá nhân")]
    public async Task<ActionResult<ApiResult<PersonalProjectMemberInfo>>> RespondPersonalProjectInvitation(
        Guid projectId, [FromBody] RespondPersonalProjectInvitationRequest request,
        CancellationToken cancellationToken)
    {
        return await Execute(new RespondPersonalProjectInvitationCommand(projectId, request.Accept),
            member => member, cancellationToken);
    }

    /// <summary>Request to join personal project / Xin tham gia dự án cá nhân</summary>
    [HttpPost("projects/personal/{projectId:guid}/join-requests")]
    [EndpointSummary("Request to join personal project / Xin tham gia dự án cá nhân")]
    public async Task<ActionResult<ApiResult<PersonalProjectMemberInfo>>> RequestPersonalProjectJoin(
        Guid projectId, CancellationToken cancellationToken)
    {
        return await Execute(new RequestPersonalProjectJoinCommand(projectId), member => member, cancellationToken);
    }

    /// <summary>Decide personal project join request / Duyệt yêu cầu tham gia dự án cá nhân</summary>
    [HttpPost("projects/personal/{projectId:guid}/join-requests/{userId:guid}/decision")]
    [EndpointSummary("Decide personal project join request / Duyệt yêu cầu tham gia dự án cá nhân")]
    public async Task<ActionResult<ApiResult<PersonalProjectMemberInfo>>> RespondPersonalProjectJoinRequest(
        Guid projectId, Guid userId, [FromBody] RespondPersonalProjectJoinRequest request,
        CancellationToken cancellationToken)
    {
        return await Execute(new RespondPersonalProjectJoinCommand(projectId, userId, request.Accept),
            member => member, cancellationToken);
    }

    /// <summary>Remove personal project member / Xóa thành viên dự án cá nhân</summary>
    [HttpDelete("projects/personal/{projectId:guid}/members/{userId:guid}")]
    [EndpointSummary("Remove personal project member / Xóa thành viên dự án cá nhân")]
    public async Task<ActionResult<ApiResult<bool>>> RemovePersonalProjectMember(
        Guid projectId, Guid userId, CancellationToken cancellationToken)
    {
        return await Execute(new RemovePersonalProjectMemberCommand(projectId, userId),
            (success, _) => success, cancellationToken);
    }

    /// <summary>List personal project milestones / Liệt kê mốc dự án cá nhân</summary>
    [HttpGet("projects/personal/{projectId:guid}/milestones")]
    [EndpointSummary("List personal project milestones / Liệt kê mốc dự án cá nhân")]
    public async Task<ActionResult<ApiResult<IReadOnlyList<ProjectMilestoneInfo>>>> ListPersonalProjectMilestones(
        Guid projectId, CancellationToken cancellationToken)
    {
        return await Execute(new ListPersonalProjectMilestonesQuery(projectId), milestones => milestones, cancellationToken);
    }

    /// <summary>Add personal project milestone / Thêm mốc dự án cá nhân</summary>
    [HttpPost("projects/personal/{projectId:guid}/milestones")]
    [EndpointSummary("Add personal project milestone / Thêm mốc dự án cá nhân")]
    public async Task<ActionResult<ApiResult<ProjectMilestoneInfo>>> AddPersonalProjectMilestone(
        Guid projectId, [FromBody] AddProjectMilestoneRequest request,
        CancellationToken cancellationToken)
    {
        return await Execute(new AddPersonalProjectMilestoneCommand(projectId, request.Title, request.DueAtUtc),
            milestone => milestone, cancellationToken);
    }

    /// <summary>Add personal project requirement / Thêm yêu cầu dự án cá nhân</summary>
    [HttpPost("projects/personal/{projectId:guid}/milestones/{milestoneId:guid}/requirements")]
    [EndpointSummary("Add personal project requirement / Thêm yêu cầu dự án cá nhân")]
    public async Task<ActionResult<ApiResult<ProjectRequirementInfo>>> AddPersonalProjectRequirement(
        Guid projectId, Guid milestoneId, [FromBody] AddProjectRequirementRequest request,
        CancellationToken cancellationToken)
    {
        return await Execute(new AddPersonalProjectRequirementCommand(projectId, milestoneId,
                request.Title, request.Weight, request.TechnologySkillId),
            requirement => requirement, cancellationToken);
    }

    /// <summary>Assign personal project requirement / Giao yêu cầu dự án cá nhân</summary>
    [HttpPatch("projects/personal/{projectId:guid}/requirements/{requirementId:guid}/assignee")]
    [EndpointSummary("Assign personal project requirement / Giao yêu cầu dự án cá nhân")]
    public async Task<ActionResult<ApiResult<ProjectRequirementInfo>>> AssignPersonalProjectRequirement(
        Guid projectId, Guid requirementId, [FromBody] AssignPersonalRequirementRequest request,
        CancellationToken cancellationToken)
    {
        return await Execute(new AssignPersonalProjectRequirementCommand(projectId, requirementId, request.UserId),
            requirement => requirement, cancellationToken);
    }

    /// <summary>Complete personal project requirement / Hoàn thành yêu cầu dự án cá nhân</summary>
    [HttpPost("projects/personal/{projectId:guid}/requirements/{requirementId:guid}/complete")]
    [EndpointSummary("Complete personal project requirement / Hoàn thành yêu cầu dự án cá nhân")]
    public async Task<ActionResult<ApiResult<ProjectRequirementInfo>>> CompletePersonalProjectRequirement(
        Guid projectId, Guid requirementId, CancellationToken cancellationToken)
    {
        return await Execute(new CompletePersonalProjectRequirementCommand(projectId, requirementId),
            requirement => requirement, cancellationToken);
    }

    /// <summary>List company project members / Liệt kê thành viên dự án công ty</summary>
    [HttpGet("companies/{companyId:guid}/projects/{companyProjectId:guid}/members")]
    [EndpointSummary("List company project members / Liệt kê thành viên dự án công ty")]
    public async Task<ActionResult<ApiResult<IReadOnlyList<CompanyProjectMemberInfo>>>> ListCompanyProjectMembers(
        Guid companyId, Guid companyProjectId, CancellationToken cancellationToken)
    {
        return await Execute(new ListCompanyProjectMembersQuery(companyId, companyProjectId),
            members => members, cancellationToken);
    }

    /// <summary>Add company project member / Thêm thành viên dự án công ty</summary>
    [HttpPost("companies/{companyId:guid}/projects/{companyProjectId:guid}/members")]
    [EndpointSummary("Add company project member / Thêm thành viên dự án công ty")]
    public async Task<ActionResult<ApiResult<CompanyProjectMemberInfo>>> AddCompanyProjectMember(
        Guid companyId, Guid companyProjectId, [FromBody] AddCompanyProjectMemberRequest request,
        CancellationToken cancellationToken)
    {
        return await Execute(new AddCompanyProjectMemberCommand(companyId, companyProjectId, request.UserId, request.Role),
            member => member, cancellationToken);
    }

    /// <summary>Remove company project member / Xóa thành viên dự án công ty</summary>
    [HttpDelete("companies/{companyId:guid}/projects/{companyProjectId:guid}/members/{projectMemberId:guid}")]
    [EndpointSummary("Remove company project member / Xóa thành viên dự án công ty")]
    public async Task<ActionResult<ApiResult<bool>>> RemoveCompanyProjectMember(
        Guid companyId, Guid companyProjectId, Guid projectMemberId, CancellationToken cancellationToken)
    {
        return await Execute(new RemoveCompanyProjectMemberCommand(companyId, companyProjectId, projectMemberId),
            (success, _) => success, cancellationToken);
    }

    /// <summary>Change company project member role / Đổi vai trò thành viên dự án công ty</summary>
    [HttpPatch("companies/{companyId:guid}/projects/{companyProjectId:guid}/members/{projectMemberId:guid}/role")]
    [EndpointSummary("Change company project member role / Đổi vai trò thành viên dự án công ty")]
    public async Task<ActionResult<ApiResult<CompanyProjectMemberInfo>>> ChangeCompanyProjectMemberRole(
        Guid companyId, Guid companyProjectId, Guid projectMemberId,
        [FromBody] ChangeCompanyProjectMemberRoleRequest request, CancellationToken cancellationToken)
    {
        return await Execute(new ChangeCompanyProjectMemberRoleCommand(
            companyId, companyProjectId, projectMemberId, request.Role), member => member, cancellationToken);
    }

    /// <summary>Change company project owner / Đổi chủ sở hữu dự án công ty</summary>
    [HttpPut("companies/{companyId:guid}/projects/{companyProjectId:guid}/owner")]
    [EndpointSummary("Change company project owner / Đổi chủ sở hữu dự án công ty")]
    public async Task<ActionResult<ApiResult<CompanyProjectMemberInfo>>> ChangeCompanyProjectOwner(
        Guid companyId, Guid companyProjectId, [FromBody] ChangeCompanyProjectOwnerRequest request,
        CancellationToken cancellationToken)
    {
        return await Execute(new ChangeCompanyProjectOwnerCommand(companyId, companyProjectId, request.ProjectMemberId),
            member => member, cancellationToken);
    }

    /// <summary>List company project milestones / Liệt kê mốc dự án công ty</summary>
    [HttpGet("companies/{companyId:guid}/projects/{companyProjectId:guid}/milestones")]
    [EndpointSummary("List company project milestones / Liệt kê mốc dự án công ty")]
    public async Task<ActionResult<ApiResult<IReadOnlyList<ProjectMilestoneInfo>>>> ListCompanyProjectMilestones(
        Guid companyId, Guid companyProjectId, CancellationToken cancellationToken)
    {
        return await Execute(new ListCompanyProjectMilestonesQuery(companyId, companyProjectId),
            milestones => milestones, cancellationToken);
    }

    /// <summary>Add company project milestone / Thêm mốc dự án công ty</summary>
    [HttpPost("companies/{companyId:guid}/projects/{companyProjectId:guid}/milestones")]
    [EndpointSummary("Add company project milestone / Thêm mốc dự án công ty")]
    public async Task<ActionResult<ApiResult<ProjectMilestoneInfo>>> AddCompanyProjectMilestone(
        Guid companyId, Guid companyProjectId, [FromBody] AddProjectMilestoneRequest request,
        CancellationToken cancellationToken)
    {
        return await Execute(new AddCompanyProjectMilestoneCommand(
            companyId, companyProjectId, request.Title, request.DueAtUtc), milestone => milestone, cancellationToken);
    }

    /// <summary>Add company project requirement / Thêm yêu cầu dự án công ty</summary>
    [HttpPost("companies/{companyId:guid}/projects/{companyProjectId:guid}/milestones/{milestoneId:guid}/requirements")]
    [EndpointSummary("Add company project requirement / Thêm yêu cầu dự án công ty")]
    public async Task<ActionResult<ApiResult<ProjectRequirementInfo>>> AddCompanyProjectRequirement(
        Guid companyId, Guid companyProjectId, Guid milestoneId,
        [FromBody] AddProjectRequirementRequest request, CancellationToken cancellationToken)
    {
        return await Execute(new AddCompanyProjectRequirementCommand(companyId, companyProjectId, milestoneId,
                request.Title, request.Weight, request.TechnologySkillId),
            requirement => requirement, cancellationToken);
    }

    /// <summary>Assign company project requirement / Giao yêu cầu dự án công ty</summary>
    [HttpPatch("companies/{companyId:guid}/projects/{companyProjectId:guid}/requirements/{requirementId:guid}/assignee")]
    [EndpointSummary("Assign company project requirement / Giao yêu cầu dự án công ty")]
    public async Task<ActionResult<ApiResult<ProjectRequirementInfo>>> AssignCompanyProjectRequirement(
        Guid companyId, Guid companyProjectId, Guid requirementId,
        [FromBody] AssignCompanyRequirementRequest request, CancellationToken cancellationToken)
    {
        return await Execute(new AssignCompanyProjectRequirementCommand(
            companyId, companyProjectId, requirementId, request.ProjectMemberId),
            requirement => requirement, cancellationToken);
    }

    /// <summary>Complete company project requirement / Hoàn thành yêu cầu dự án công ty</summary>
    [HttpPost("companies/{companyId:guid}/projects/{companyProjectId:guid}/requirements/{requirementId:guid}/complete")]
    [EndpointSummary("Complete company project requirement / Hoàn thành yêu cầu dự án công ty")]
    public async Task<ActionResult<ApiResult<ProjectRequirementInfo>>> CompleteCompanyProjectRequirement(
        Guid companyId, Guid companyProjectId, Guid requirementId, CancellationToken cancellationToken)
    {
        return await Execute(new CompleteCompanyProjectRequirementCommand(companyId, companyProjectId, requirementId),
            requirement => requirement, cancellationToken);
    }

    /// <summary>Get company project repository / Lấy kho mã dự án công ty</summary>
    [HttpGet("companies/{companyId:guid}/projects/{companyProjectId:guid}/repository")]
    [EndpointSummary("Get company project repository / Lấy kho mã dự án công ty")]
    public async Task<ActionResult<ApiResult<ProjectRepositoryInfo>>> GetCompanyProjectRepository(
        Guid companyId, Guid companyProjectId, CancellationToken cancellationToken)
    {
        return await Execute(new GetCompanyProjectRepositoryQuery(companyId, companyProjectId),
            repository => repository, cancellationToken);
    }

    /// <summary>Create company project repository / Tạo kho mã dự án công ty</summary>
    [HttpPost("companies/{companyId:guid}/projects/{companyProjectId:guid}/repository")]
    [EndpointSummary("Create company project repository / Tạo kho mã dự án công ty")]
    public async Task<ActionResult<ApiResult<ProjectRepositoryInfo>>> CreateCompanyProjectRepository(
        Guid companyId, Guid companyProjectId, [FromBody] CreateCompanyProjectRepositoryRequest request,
        CancellationToken cancellationToken)
    {
        return await Execute(new CreateCompanyProjectRepositoryCommand(companyId, companyProjectId,
                request.StorageProvider, request.StorageRootRef),
            repository => repository, cancellationToken);
    }

    /// <summary>Commit company project revision / Tạo commit dự án công ty</summary>
    [HttpPost("companies/{companyId:guid}/projects/{companyProjectId:guid}/repository/revisions")]
    [EndpointSummary("Commit company project revision / Tạo commit dự án công ty")]
    public async Task<ActionResult<ApiResult<ProjectRevisionInfo>>> CommitCompanyProjectRevision(
        Guid companyId, Guid companyProjectId, [FromBody] CommitProjectRevisionRequest request,
        CancellationToken cancellationToken)
    {
        return await Execute(new CommitCompanyProjectRevisionCommand(companyId, companyProjectId,
                request.ExpectedParentId, request.Message, request.Files),
            revision => revision, cancellationToken);
    }

    /// <summary>Review company project revision / Duyệt commit dự án công ty</summary>
    [HttpPost("companies/{companyId:guid}/projects/{companyProjectId:guid}/repository/revisions/{revisionId:guid}/reviews")]
    [EndpointSummary("Review company project revision / Duyệt commit dự án công ty")]
    public async Task<ActionResult<ApiResult<ProjectRevisionInfo>>> ReviewCompanyProjectRevision(
        Guid companyId, Guid companyProjectId, Guid revisionId,
        [FromBody] ReviewProjectRevisionRequest request, CancellationToken cancellationToken)
    {
        return await Execute(new ReviewCompanyProjectRevisionCommand(companyId, companyProjectId, revisionId,
                request.Target, request.Result, request.Comment),
            revision => revision, cancellationToken);
    }

    /// <summary>Promote company project revision / Thăng cấp commit dự án công ty</summary>
    [HttpPost("companies/{companyId:guid}/projects/{companyProjectId:guid}/repository/revisions/{revisionId:guid}/promote")]
    [EndpointSummary("Promote company project revision / Thăng cấp commit dự án công ty")]
    public async Task<ActionResult<ApiResult<ProjectRepositoryInfo>>> PromoteCompanyProjectRevision(
        Guid companyId, Guid companyProjectId, Guid revisionId,
        [FromBody] PromoteProjectRevisionRequest request, CancellationToken cancellationToken)
    {
        return await Execute(new PromoteCompanyProjectRevisionCommand(
                companyId, companyProjectId, revisionId, request.Target),
            repository => repository, cancellationToken);
    }

    /// <summary>Rollback company project revision / Khôi phục commit dự án công ty</summary>
    [HttpPost("companies/{companyId:guid}/projects/{companyProjectId:guid}/repository/revisions/{revisionId:guid}/rollback")]
    [EndpointSummary("Rollback company project revision / Khôi phục commit dự án công ty")]
    public async Task<ActionResult<ApiResult<ProjectRepositoryInfo>>> RollbackCompanyProjectRevision(
        Guid companyId, Guid companyProjectId, Guid revisionId, CancellationToken cancellationToken)
    {
        return await Execute(new RollbackCompanyProjectRevisionCommand(companyId, companyProjectId, revisionId),
            repository => repository, cancellationToken);
    }

    /// <summary>Redact company project revision / Che commit dự án công ty</summary>
    [HttpPost("companies/{companyId:guid}/projects/{companyProjectId:guid}/repository/revisions/{revisionId:guid}/redact")]
    [EndpointSummary("Redact company project revision / Che commit dự án công ty")]
    public async Task<ActionResult<ApiResult<ProjectRevisionInfo>>> RedactCompanyProjectRevision(
        Guid companyId, Guid companyProjectId, Guid revisionId, CancellationToken cancellationToken)
    {
        return await Execute(new RedactCompanyProjectRevisionCommand(companyId, companyProjectId, revisionId),
            revision => revision, cancellationToken);
    }

    /// <summary>Register company project workspace / Đăng ký workspace dự án công ty</summary>
    [HttpPost("companies/{companyId:guid}/projects/{companyProjectId:guid}/repository/workspaces")]
    [EndpointSummary("Register company project workspace / Đăng ký workspace dự án công ty")]
    public async Task<ActionResult<ApiResult<ProjectWorkspaceInfo>>> RegisterCompanyProjectWorkspace(
        Guid companyId, Guid companyProjectId, [FromBody] RegisterCompanyProjectWorkspaceRequest request,
        CancellationToken cancellationToken)
    {
        return await Execute(new RegisterCompanyProjectWorkspaceCommand(
                companyId, companyProjectId, request.DeviceName),
            workspace => workspace, cancellationToken);
    }

    /// <summary>Sync company project workspace / Đồng bộ workspace dự án công ty</summary>
    [HttpPost("companies/{companyId:guid}/projects/{companyProjectId:guid}/repository/workspaces/{workspaceId:guid}/sync")]
    [EndpointSummary("Sync company project workspace / Đồng bộ workspace dự án công ty")]
    public async Task<ActionResult<ApiResult<ProjectWorkspaceInfo>>> SyncCompanyProjectWorkspace(
        Guid companyId, Guid companyProjectId, Guid workspaceId,
        [FromBody] SyncProjectWorkspaceRequest request, CancellationToken cancellationToken)
    {
        return await Execute(new SyncCompanyProjectWorkspaceCommand(
                companyId, companyProjectId, workspaceId, request.RevisionId),
            workspace => workspace, cancellationToken);
    }

    /// <summary>Revoke company project workspace / Thu hồi workspace dự án công ty</summary>
    [HttpDelete("companies/{companyId:guid}/projects/{companyProjectId:guid}/repository/workspaces/{workspaceId:guid}")]
    [EndpointSummary("Revoke company project workspace / Thu hồi workspace dự án công ty")]
    public async Task<ActionResult<ApiResult<ProjectWorkspaceInfo>>> RevokeCompanyProjectWorkspace(
        Guid companyId, Guid companyProjectId, Guid workspaceId, CancellationToken cancellationToken)
    {
        return await Execute(new RevokeCompanyProjectWorkspaceCommand(companyId, companyProjectId, workspaceId),
            workspace => workspace, cancellationToken);
    }
}
