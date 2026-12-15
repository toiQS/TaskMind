using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskMind.ApplicationLayer.Features.Courses;
using TaskMind.ApplicationLayer.Features.Projects;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.APIs.Controllers;

public sealed class ProjectsAndCoursesController : ScaffoldControllerBase
{
    private readonly ISender _sender;

    public ProjectsAndCoursesController(ISender sender) => _sender = sender;

    [HttpGet("projects")]
    [EndpointSummary("List Projects")]
    [AllowAnonymous]
    public async Task<IActionResult> ListProjects(
        [FromQuery] string? source,
        [FromQuery] string? status,
        [FromQuery] string? keyword,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] bool onlyOwnedByCurrentUser = false,
        CancellationToken cancellationToken = default) =>
        ToActionResult(await _sender.Send(
            new ListProjectsQuery(source, status, keyword, page, pageSize, onlyOwnedByCurrentUser),
            cancellationToken));

    [HttpPost("projects")]
    [EndpointSummary("Create Project")]
    public async Task<IActionResult> CreateProject([FromBody] ProjectRequest request, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new CreateProjectCommand(request), cancellationToken));
    [HttpGet("projects/{projectId:guid}")]
    [EndpointSummary("Get Project")]
    [AllowAnonymous]
    public async Task<IActionResult> GetProject(Guid projectId, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new GetProjectQuery(projectId), cancellationToken));

    [HttpPatch("projects/{projectId:guid}")]
    [EndpointSummary("Update Project")]
    public async Task<IActionResult> UpdateProject(Guid projectId, [FromBody] UpdateProjectRequest request, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new UpdateProjectCommand(projectId, request.Title, request.Description), cancellationToken));

    [HttpPost("projects/{projectId:guid}/pause")]
    [EndpointSummary("Pause Project")]
    public async Task<IActionResult> PauseProject(Guid projectId, [FromBody] ProjectReasonRequest request, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new ProjectStatusCommand(projectId, ProjectStatus.Paused, false, request.Reason), cancellationToken));

    [HttpPost("projects/{projectId:guid}/resume")]
    [EndpointSummary("Resume Project")]
    public async Task<IActionResult> ResumeProject(Guid projectId, [FromBody] ProjectReasonRequest request, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new ProjectStatusCommand(projectId, ProjectStatus.InProgress, false, request.Reason), cancellationToken));

    [HttpPost("projects/{projectId:guid}/complete")]
    [EndpointSummary("Complete Project")]
    public async Task<IActionResult> CompleteProject(Guid projectId, [FromBody] ProjectReasonRequest request, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new ProjectStatusCommand(projectId, ProjectStatus.Completed, false, request.Reason), cancellationToken));

    [HttpPost("projects/{projectId:guid}/cancel")]
    [EndpointSummary("Cancel Project")]
    public async Task<IActionResult> CancelProject(Guid projectId, [FromBody] ProjectReasonRequest request, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new ProjectStatusCommand(projectId, ProjectStatus.Cancelled, false, request.Reason), cancellationToken));

    [HttpPost("admin/projects/{projectId:guid}/force-pause")]
    [Authorize(Roles = "Admin")]
    [EndpointSummary("Force Pause Project")]
    public async Task<IActionResult> ForcePauseProject(Guid projectId, [FromBody] ProjectReasonRequest request, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new ProjectStatusCommand(projectId, ProjectStatus.Paused, true, request.Reason), cancellationToken));

    [HttpPost("admin/projects/{projectId:guid}/force-cancel")]
    [Authorize(Roles = "Admin")]
    [EndpointSummary("Force Cancel Project")]
    public async Task<IActionResult> ForceCancelProject(Guid projectId, [FromBody] ProjectReasonRequest request, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new ProjectStatusCommand(projectId, ProjectStatus.Cancelled, true, request.Reason), cancellationToken));

    [HttpGet("projects/{projectId:guid}/members")]
    [EndpointSummary("List Project Members")]
    public async Task<IActionResult> ListProjectMembers(Guid projectId, [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default) =>
        ToActionResult(await _sender.Send(new ListProjectMembersQuery(projectId, status, page, pageSize), cancellationToken));

    [HttpPost("projects/{projectId:guid}/members")]
    [EndpointSummary("Add Project Member")]
    public async Task<IActionResult> AddProjectMember(Guid projectId, [FromBody] ProjectMemberRequest request, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new AddProjectMemberCommand(projectId, request.AccountId, request.Role), cancellationToken));

    [HttpPatch("projects/{projectId:guid}/members/{memberId:guid}/role")]
    [EndpointSummary("Change Project Member Role")]
    public async Task<IActionResult> ChangeProjectMemberRole(Guid projectId, Guid memberId, [FromBody] ProjectMemberRoleRequest request, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new ChangeProjectMemberRoleCommand(projectId, memberId, request.Role), cancellationToken));

    [HttpPost("projects/{projectId:guid}/members/{memberId:guid}/leave")]
    [EndpointSummary("Leave Project")]
    public async Task<IActionResult> LeaveProject(Guid projectId, Guid memberId, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new LeaveProjectCommand(projectId, memberId), cancellationToken));

    [HttpPost("admin/projects/{projectId:guid}/members/{memberId:guid}/remove")]
    [Authorize(Roles = "Admin")]
    [EndpointSummary("Force Remove Project Member")]
    public async Task<IActionResult> ForceRemoveProjectMember(Guid projectId, Guid memberId, [FromBody] ProjectReasonRequest request, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new ForceRemoveProjectMemberCommand(projectId, memberId, request.Reason), cancellationToken));

    [HttpPost("projects/{projectId:guid}/repository")]
    [EndpointSummary("Create Project Resource Repository")]
    public async Task<IActionResult> CreateProjectRepository(
        Guid projectId, [FromBody] CreateProjectRepositoryRequest request, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new CreateProjectRepositoryCommand(projectId, request), cancellationToken));

    [HttpGet("projects/{projectId:guid}/repository")]
    [EndpointSummary("Get Project Resource Repository")]
    public async Task<IActionResult> GetProjectRepository(Guid projectId, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new GetProjectRepositoryQuery(projectId), cancellationToken));

    [HttpPost("projects/{projectId:guid}/repository/environments/{environment}/files/versions")]
    [EndpointSummary("Save Project File Version")]
    public async Task<IActionResult> SaveStorageFileVersion(
        Guid projectId, string environment, [FromBody] SaveStorageFileVersionRequest request,
        CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new SaveStorageFileVersionCommand(projectId, environment, request), cancellationToken));

    [HttpGet("projects/{projectId:guid}/repository/environments/{environment}/files/versions")]
    [EndpointSummary("List Project File Versions")]
    public async Task<IActionResult> ListStorageFileVersions(
        Guid projectId, string environment, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 100, CancellationToken cancellationToken = default) =>
        ToActionResult(await _sender.Send(
            new ListStorageFileVersionsQuery(projectId, environment, page, pageSize), cancellationToken));

    [HttpGet("projects/{projectId:guid}/repository/revisions")]
    [EndpointSummary("List Project Revisions")]
    public async Task<IActionResult> ListProjectRevisions(
        Guid projectId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        ToActionResult(await _sender.Send(new ListProjectRevisionsQuery(projectId, page, pageSize), cancellationToken));

    [HttpGet("projects/{projectId:guid}/repository/promotions")]
    [EndpointSummary("List Revision Promotions")]
    public async Task<IActionResult> ListRevisionPromotions(
        Guid projectId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        ToActionResult(await _sender.Send(new ListRevisionPromotionsQuery(projectId, page, pageSize), cancellationToken));

    [HttpPost("projects/{projectId:guid}/repository/workspaces")]
    [EndpointSummary("Register Project Workspace")]
    public async Task<IActionResult> RegisterProjectWorkspace(
        Guid projectId, [FromBody] RegisterProjectWorkspaceRequest request, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new RegisterProjectWorkspaceCommand(projectId, request), cancellationToken));

    [HttpPost("projects/{projectId:guid}/repository/workspaces/{workspaceId:guid}/pull")]
    [EndpointSummary("Pull Project Workspace Snapshot")]
    public async Task<IActionResult> PullProjectWorkspace(
        Guid projectId, Guid workspaceId, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new PullProjectWorkspaceCommand(projectId, workspaceId), cancellationToken));

    [HttpPost("projects/{projectId:guid}/repository/revisions")]
    [EndpointSummary("Push Project Revision Metadata")]
    public async Task<IActionResult> PushProjectRevision(
        Guid projectId, [FromBody] PushProjectRevisionRequest request, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new PushProjectRevisionCommand(projectId, request), cancellationToken));

    [HttpPost("projects/{projectId:guid}/repository/revisions/{revisionId:guid}/reviews")]
    [EndpointSummary("Review Project Revision")]
    public async Task<IActionResult> ReviewProjectRevision(
        Guid projectId, Guid revisionId, [FromBody] ReviewProjectRevisionRequest request, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new ReviewProjectRevisionCommand(projectId, revisionId, request), cancellationToken));

    [HttpPost("projects/{projectId:guid}/repository/promote")]
    [EndpointSummary("Promote Project Revision")]
    public async Task<IActionResult> PromoteProjectRevision(
        Guid projectId, [FromBody] PromoteProjectRevisionRequest request, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new PromoteProjectRevisionCommand(projectId, request), cancellationToken));

    [HttpPost("admin/projects/{projectId:guid}/repository/revisions/{revisionId:guid}/redact")]
    [Authorize(Roles = "Admin")]
    [EndpointSummary("Redact Project Revision Metadata")]
    public async Task<IActionResult> RedactProjectRevision(
        Guid projectId, Guid revisionId, [FromBody] RedactProjectRevisionRequest request,
        CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new RedactProjectRevisionCommand(projectId, revisionId, request), cancellationToken));

    [HttpDelete("projects/{projectId:guid}/repository/workspaces/{workspaceId:guid}")]
    [EndpointSummary("Revoke Project Workspace")]
    public async Task<IActionResult> RevokeProjectWorkspace(
        Guid projectId, Guid workspaceId, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new RevokeProjectWorkspaceCommand(projectId, workspaceId), cancellationToken));

    [HttpPost("projects/{projectId:guid}/course-links")]
    [EndpointSummary("Link Course")]
    public async Task<IActionResult> LinkCourse(
        Guid projectId, [FromBody] CourseLinkRequest request, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new LinkCourseCommand(projectId, request.CourseId), cancellationToken));

    [HttpDelete("projects/{projectId:guid}/course-links/{courseId:guid}")]
    [EndpointSummary("Unlink Course")]
    public async Task<IActionResult> UnlinkCourse(
        Guid projectId, Guid courseId, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new UnlinkCourseCommand(projectId, courseId), cancellationToken));

    [HttpGet("schools/{schoolId:guid}/course-offerings")]
    [EndpointSummary("List School Course Offerings")]
    public async Task<IActionResult> ListCourseOfferings(
        Guid schoolId, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new ListCourseOfferingsQuery(schoolId), cancellationToken));

    [HttpPost("schools/{schoolId:guid}/course-offerings")]
    [EndpointSummary("Create School Course Offering")]
    public async Task<IActionResult> CreateCourseOffering(
        Guid schoolId,
        [FromBody] CourseOfferingRequest request,
        CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new CreateCourseOfferingCommand(schoolId, request), cancellationToken));

    [HttpPatch("schools/{schoolId:guid}/course-offerings/{offeringId:guid}")]
    [EndpointSummary("Update Course Offering Schedule")]
    public async Task<IActionResult> UpdateCourseOffering(
        Guid schoolId,
        Guid offeringId,
        [FromBody] UpdateCourseOfferingRequest request,
        CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new UpdateCourseOfferingCommand(schoolId, offeringId, request), cancellationToken));

    [HttpPatch("schools/{schoolId:guid}/course-offerings/{offeringId:guid}/registration")]
    [EndpointSummary("Set Course Offering Registration")]
    public async Task<IActionResult> SetCourseOfferingRegistration(
        Guid schoolId,
        Guid offeringId,
        [FromBody] SetCourseOfferingRegistrationRequest request,
        CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new SetCourseOfferingRegistrationCommand(schoolId, offeringId, request.IsOpen),
            cancellationToken));

    [HttpPost("course-offerings/{offeringId:guid}/registration")]
    [EndpointSummary("Register for Course Offering")]
    public async Task<IActionResult> RegisterCourseOffering(
        Guid offeringId, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new RegisterCourseOfferingCommand(offeringId), cancellationToken));

    [HttpDelete("course-offerings/{offeringId:guid}/registration")]
    [EndpointSummary("Withdraw from Course Offering")]
    public async Task<IActionResult> WithdrawCourseOffering(
        Guid offeringId, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new WithdrawCourseOfferingCommand(offeringId), cancellationToken));

    [HttpGet("schools/{schoolId:guid}/project-topics")]
    [EndpointSummary("List School Project Topics")]
    public async Task<IActionResult> ListSchoolProjectTopics(
        Guid schoolId, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new ListSchoolProjectTopicsQuery(schoolId), cancellationToken));

    [HttpPost("schools/{schoolId:guid}/project-topics")]
    [EndpointSummary("Create School Project Topic")]
    public async Task<IActionResult> CreateSchoolProjectTopic(
        Guid schoolId,
        [FromBody] CreateSchoolProjectTopicRequest request,
        CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new CreateSchoolProjectTopicCommand(schoolId, request), cancellationToken));

    [HttpPatch("project-topics/{topicId:guid}/open")]
    [EndpointSummary("Open or Close Project Topic")]
    public async Task<IActionResult> SetSchoolProjectTopicOpen(
        Guid topicId,
        [FromBody] SetSchoolProjectTopicOpenRequest request,
        CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new SetSchoolProjectTopicOpenCommand(topicId, request.IsOpen), cancellationToken));

    [HttpPost("project-topics/{topicId:guid}/teams")]
    [EndpointSummary("Submit Project Team")]
    public async Task<IActionResult> SubmitSchoolProjectTeam(
        Guid topicId,
        [FromBody] SubmitSchoolProjectTeamRequest request,
        CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new SubmitSchoolProjectTeamCommand(topicId, request), cancellationToken));

    [HttpPatch("project-topics/{topicId:guid}/teams/{teamId:guid}/review")]
    [EndpointSummary("Review Project Team")]
    public async Task<IActionResult> ReviewSchoolProjectTeam(
        Guid topicId,
        Guid teamId,
        [FromBody] ReviewSchoolProjectTeamRequest request,
        CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new ReviewSchoolProjectTeamCommand(topicId, teamId, request), cancellationToken));

    [HttpGet("projects/{projectId:guid}/progress")]
    [EndpointSummary("Get Project Milestones and Progress")]
    public async Task<IActionResult> GetProjectProgress(
        Guid projectId, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new GetProjectProgressQuery(projectId), cancellationToken));

    [HttpPost("projects/{projectId:guid}/milestones")]
    [EndpointSummary("Create Project Milestone")]
    public async Task<IActionResult> CreateProjectMilestone(
        Guid projectId,
        [FromBody] CreateProjectMilestoneRequest request,
        CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new CreateProjectMilestoneCommand(projectId, request), cancellationToken));

    [HttpPatch("projects/{projectId:guid}/milestones/{milestoneId:guid}")]
    [EndpointSummary("Update Project Milestone")]
    public async Task<IActionResult> UpdateProjectMilestone(
        Guid projectId,
        Guid milestoneId,
        [FromBody] UpdateProjectMilestoneRequest request,
        CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new UpdateProjectMilestoneCommand(projectId, milestoneId, request), cancellationToken));

    [HttpDelete("projects/{projectId:guid}/milestones/{milestoneId:guid}")]
    [EndpointSummary("Delete Project Milestone")]
    public async Task<IActionResult> DeleteProjectMilestone(
        Guid projectId, Guid milestoneId, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new DeleteProjectMilestoneCommand(projectId, milestoneId), cancellationToken));

    [HttpPost("projects/{projectId:guid}/milestones/{milestoneId:guid}/requirements")]
    [EndpointSummary("Add Project Milestone Requirement")]
    public async Task<IActionResult> AddProjectMilestoneRequirement(
        Guid projectId,
        Guid milestoneId,
        [FromBody] AddProjectMilestoneRequirementRequest request,
        CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new AddProjectMilestoneRequirementCommand(projectId, milestoneId, request), cancellationToken));

    [HttpDelete("projects/{projectId:guid}/milestones/{milestoneId:guid}/requirements/{requirementId:guid}")]
    [EndpointSummary("Remove Project Milestone Requirement")]
    public async Task<IActionResult> RemoveProjectMilestoneRequirement(
        Guid projectId, Guid milestoneId, Guid requirementId, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new RemoveProjectMilestoneRequirementCommand(projectId, milestoneId, requirementId), cancellationToken));

    [HttpPatch("projects/{projectId:guid}/milestones/{milestoneId:guid}/requirements/{requirementId:guid}/completion")]
    [EndpointSummary("Update Project Milestone Requirement Completion")]
    public async Task<IActionResult> SetProjectMilestoneRequirementCompletion(
        Guid projectId,
        Guid milestoneId,
        Guid requirementId,
        [FromBody] SetProjectMilestoneRequirementCompletionRequest request,
        CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new SetProjectMilestoneRequirementCompletionCommand(
                projectId, milestoneId, requirementId, request.IsCompleted),
            cancellationToken));

    [HttpGet("schools/{schoolId:guid}/courses")]
    [EndpointSummary("List Courses")]
    [AllowAnonymous]
    public async Task<IActionResult> ListCourses(
        Guid schoolId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        ToActionResult(await _sender.Send(
            new ListCoursesQuery(schoolId, page, pageSize), cancellationToken));

    [HttpPost("schools/{schoolId:guid}/courses")]
    [EndpointSummary("Create Course")]
    public async Task<IActionResult> CreateCourse(
        Guid schoolId,
        [FromBody] CreateCourseRequest request,
        CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new CreateCourseCommand(schoolId, request.Name, request.TeacherId),
            cancellationToken));

    [HttpGet("courses/{courseId:guid}")]
    [EndpointSummary("Get Course")]
    [AllowAnonymous]
    public async Task<IActionResult> GetCourse(
        Guid courseId,
        CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new GetCourseQuery(courseId), cancellationToken));

    [HttpPatch("courses/{courseId:guid}")]
    [EndpointSummary("Update Course")]
    public async Task<IActionResult> UpdateCourse(
        Guid courseId,
        [FromBody] CourseRequest request,
        CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new UpdateCourseCommand(courseId, request.Name), cancellationToken));

    [HttpPut("courses/{courseId:guid}/teacher")]
    [EndpointSummary("Assign Course Teacher")]
    public async Task<IActionResult> AssignCourseTeacher(
        Guid courseId,
        [FromBody] AssignCourseTeacherRequest request,
        CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new AssignCourseTeacherCommand(courseId, request.TeacherId),
            cancellationToken));

    [HttpPost("courses/{courseId:guid}/students")]
    [EndpointSummary("Add Course Student")]
    public async Task<IActionResult> AddCourseStudent(
        Guid courseId,
        [FromBody] CourseStudentRequest request,
        CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new AddCourseStudentCommand(courseId, request.StudentId),
            cancellationToken));

    [HttpDelete("courses/{courseId:guid}/students/{studentId:guid}")]
    [EndpointSummary("Remove Course Student")]
    public async Task<IActionResult> RemoveCourseStudent(
        Guid courseId,
        Guid studentId,
        CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new RemoveCourseStudentCommand(courseId, studentId),
            cancellationToken));
}

public sealed record CreateCourseRequest(string Name, Guid TeacherId);
public sealed record CourseLinkRequest(Guid CourseId);
