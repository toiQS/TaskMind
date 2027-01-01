using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Entities.ProjectGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Projects;

public sealed class PersonalProjectWorkflowHandlers(
    IApplicationDbContext db, ICurrentSessionProvider session) :
    IRequestHandler<ListPersonalProjectMembersQuery, ServiceResult<IReadOnlyList<PersonalProjectMemberInfo>>>,
    IRequestHandler<ListPersonalProjectMilestonesQuery, ServiceResult<IReadOnlyList<ProjectMilestoneInfo>>>,
    IRequestHandler<InvitePersonalProjectMemberCommand, ServiceResult<PersonalProjectMemberInfo>>,
    IRequestHandler<RespondPersonalProjectInvitationCommand, ServiceResult<PersonalProjectMemberInfo>>,
    IRequestHandler<RequestPersonalProjectJoinCommand, ServiceResult<PersonalProjectMemberInfo>>,
    IRequestHandler<RespondPersonalProjectJoinCommand, ServiceResult<PersonalProjectMemberInfo>>,
    IRequestHandler<RemovePersonalProjectMemberCommand, ServiceResult>,
    IRequestHandler<AddPersonalProjectMilestoneCommand, ServiceResult<ProjectMilestoneInfo>>,
    IRequestHandler<AddPersonalProjectRequirementCommand, ServiceResult<ProjectRequirementInfo>>,
    IRequestHandler<AssignPersonalProjectRequirementCommand, ServiceResult<ProjectRequirementInfo>>,
    IRequestHandler<CompletePersonalProjectRequirementCommand, ServiceResult<ProjectRequirementInfo>>
{
    public async Task<ServiceResult<IReadOnlyList<PersonalProjectMemberInfo>>> Handle(
        ListPersonalProjectMembersQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<IReadOnlyList<PersonalProjectMemberInfo>>.Unauthorized();
        var project = await ProjectWorkflowSupport.LoadPersonalProject(db, query.ProjectId, ct);
        if (project is null) return ServiceResult<IReadOnlyList<PersonalProjectMemberInfo>>.NotFound();
        if (!ProjectWorkflowSupport.CanReadPersonalProject(project, userId))
            return ServiceResult<IReadOnlyList<PersonalProjectMemberInfo>>.Forbidden();
        return ServiceResult<IReadOnlyList<PersonalProjectMemberInfo>>.Success(
            project.Members.Select(member => ProjectWorkflowSupport.Map(member)).ToArray());
    }

    public async Task<ServiceResult<IReadOnlyList<ProjectMilestoneInfo>>> Handle(
        ListPersonalProjectMilestonesQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<IReadOnlyList<ProjectMilestoneInfo>>.Unauthorized();
        var project = await ProjectWorkflowSupport.LoadPersonalProject(db, query.ProjectId, ct);
        if (project is null) return ServiceResult<IReadOnlyList<ProjectMilestoneInfo>>.NotFound();
        if (!ProjectWorkflowSupport.CanReadPersonalProject(project, userId))
            return ServiceResult<IReadOnlyList<ProjectMilestoneInfo>>.Forbidden();
        return ServiceResult<IReadOnlyList<ProjectMilestoneInfo>>.Success(
            ProjectWorkflowSupport.MapMilestones(project));
    }

    public async Task<ServiceResult<PersonalProjectMemberInfo>> Handle(
        InvitePersonalProjectMemberCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } actorId) return ServiceResult<PersonalProjectMemberInfo>.Unauthorized();
        var project = await ProjectWorkflowSupport.LoadPersonalProject(db, command.ProjectId, ct);
        if (project is null) return ServiceResult<PersonalProjectMemberInfo>.NotFound("Không tìm thấy dự án cá nhân.");
        var user = await db.Users.SingleOrDefaultAsync(item =>
            item.Id == command.UserId && item.Status == EntityStatus.Active, ct);
        if (user is null) return ServiceResult<PersonalProjectMemberInfo>.NotFound("Không tìm thấy người dùng đang hoạt động.");

        var invited = project.Invite(actorId, user);
        if (!invited.IsSuccess) return ProjectWorkflowSupport.ToResult<PersonalProjectMemberInfo>(invited);
        await db.SaveChangesAsync(ct);
        return ServiceResult<PersonalProjectMemberInfo>.Success(
            ProjectWorkflowSupport.Map(project.Members.Single(member => member.UserId == command.UserId)));
    }

    public async Task<ServiceResult<PersonalProjectMemberInfo>> Handle(
        RespondPersonalProjectInvitationCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<PersonalProjectMemberInfo>.Unauthorized();
        var project = await ProjectWorkflowSupport.LoadPersonalProject(db, command.ProjectId, ct);
        if (project is null) return ServiceResult<PersonalProjectMemberInfo>.NotFound("Không tìm thấy dự án cá nhân.");
        var response = project.RespondInvitation(userId, command.Accept);
        if (!response.IsSuccess) return ProjectWorkflowSupport.ToResult<PersonalProjectMemberInfo>(response);
        await db.SaveChangesAsync(ct);
        return ServiceResult<PersonalProjectMemberInfo>.Success(
            ProjectWorkflowSupport.Map(project.Members.Single(member => member.UserId == userId)));
    }

    public async Task<ServiceResult<PersonalProjectMemberInfo>> Handle(
        RequestPersonalProjectJoinCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<PersonalProjectMemberInfo>.Unauthorized();
        var project = await ProjectWorkflowSupport.LoadPersonalProject(db, command.ProjectId, ct);
        if (project is null) return ServiceResult<PersonalProjectMemberInfo>.NotFound("Không tìm thấy dự án cá nhân.");
        var user = await db.Users.SingleOrDefaultAsync(item =>
            item.Id == userId && item.Status == EntityStatus.Active, ct);
        if (user is null) return ServiceResult<PersonalProjectMemberInfo>.Forbidden("Tài khoản không hoạt động.");
        var publication = await db.ProjectPublications.SingleOrDefaultAsync(item =>
            item.ProjectId == project.ProjectId && item.Status == EntityStatus.Active, ct);
        if (publication is null)
            return ServiceResult<PersonalProjectMemberInfo>.NotFound("Dự án chưa có tin công khai đang hoạt động.");

        var requested = project.RequestJoin(user, publication, DateTime.UtcNow);
        if (!requested.IsSuccess) return ProjectWorkflowSupport.ToResult<PersonalProjectMemberInfo>(requested);
        await db.SaveChangesAsync(ct);
        return ServiceResult<PersonalProjectMemberInfo>.Success(
            ProjectWorkflowSupport.Map(project.Members.Single(member => member.UserId == userId)));
    }

    public async Task<ServiceResult<PersonalProjectMemberInfo>> Handle(
        RespondPersonalProjectJoinCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } actorId) return ServiceResult<PersonalProjectMemberInfo>.Unauthorized();
        var project = await ProjectWorkflowSupport.LoadPersonalProject(db, command.ProjectId, ct);
        if (project is null) return ServiceResult<PersonalProjectMemberInfo>.NotFound("Không tìm thấy dự án cá nhân.");
        var response = project.RespondJoinRequest(actorId, command.UserId, command.Accept);
        if (!response.IsSuccess) return ProjectWorkflowSupport.ToResult<PersonalProjectMemberInfo>(response);
        await db.SaveChangesAsync(ct);
        return ServiceResult<PersonalProjectMemberInfo>.Success(
            ProjectWorkflowSupport.Map(project.Members.Single(member => member.UserId == command.UserId)));
    }

    public async Task<ServiceResult> Handle(RemovePersonalProjectMemberCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } actorId) return ServiceResult.Unauthorized();
        var project = await ProjectWorkflowSupport.LoadPersonalProject(db, command.ProjectId, ct);
        if (project is null) return ServiceResult.NotFound("Không tìm thấy dự án cá nhân.");
        var removed = project.Remove(actorId, command.UserId);
        if (!removed.IsSuccess) return removed;
        await db.SaveChangesAsync(ct);
        return removed;
    }

    public async Task<ServiceResult<ProjectMilestoneInfo>> Handle(
        AddPersonalProjectMilestoneCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ProjectMilestoneInfo>.Unauthorized();
        var project = await ProjectWorkflowSupport.LoadPersonalProject(db, command.ProjectId, ct);
        if (project is null) return ServiceResult<ProjectMilestoneInfo>.NotFound();
        var priorIds = project.Project.Milestones.Select(milestone => milestone.Id).ToHashSet();
        var added = project.AddMilestone(userId, command.Title, command.DueAtUtc);
        if (!added.IsSuccess) return ProjectWorkflowSupport.ToResult<ProjectMilestoneInfo>(added);
        await db.SaveChangesAsync(ct);
        var milestone = project.Project.Milestones.Single(item => !priorIds.Contains(item.Id));
        return ServiceResult<ProjectMilestoneInfo>.Success(
            ProjectWorkflowSupport.MapMilestone(milestone, memberId =>
                project.Members.FirstOrDefault(member => member.Id == memberId)?.UserId));
    }

    public async Task<ServiceResult<ProjectRequirementInfo>> Handle(
        AddPersonalProjectRequirementCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ProjectRequirementInfo>.Unauthorized();
        var project = await ProjectWorkflowSupport.LoadPersonalProject(db, command.ProjectId, ct);
        if (project is null) return ServiceResult<ProjectRequirementInfo>.NotFound();
        var milestone = project.Project.Milestones.SingleOrDefault(item => item.Id == command.MilestoneId);
        if (milestone is null) return ServiceResult<ProjectRequirementInfo>.NotFound("Không tìm thấy mốc dự án.");
        var technology = await LoadTechnology(command.TechnologySkillId, ct);
        if (command.TechnologySkillId is not null && technology is null)
            return ServiceResult<ProjectRequirementInfo>.NotFound("Không tìm thấy kỹ năng công nghệ.");
        var priorIds = milestone.Requirements.Select(item => item.Id).ToHashSet();
        var added = project.AddRequirement(userId, command.MilestoneId,
            command.Title, command.Weight, technology);
        if (!added.IsSuccess) return ProjectWorkflowSupport.ToResult<ProjectRequirementInfo>(added);
        await db.SaveChangesAsync(ct);
        var requirement = milestone.Requirements.Single(item => !priorIds.Contains(item.Id));
        return ServiceResult<ProjectRequirementInfo>.Success(ProjectWorkflowSupport.MapRequirement(
            requirement, memberId => project.Members.FirstOrDefault(member => member.Id == memberId)?.UserId));
    }

    public async Task<ServiceResult<ProjectRequirementInfo>> Handle(
        AssignPersonalProjectRequirementCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ProjectRequirementInfo>.Unauthorized();
        var project = await ProjectWorkflowSupport.LoadPersonalProject(db, command.ProjectId, ct);
        if (project is null) return ServiceResult<ProjectRequirementInfo>.NotFound();
        var requirement = project.Project.Milestones.SelectMany(milestone => milestone.Requirements)
            .SingleOrDefault(item => item.Id == command.RequirementId);
        if (requirement is null) return ServiceResult<ProjectRequirementInfo>.NotFound("Không tìm thấy yêu cầu.");
        var assigned = project.Assign(userId, command.RequirementId, command.UserId);
        if (!assigned.IsSuccess) return ProjectWorkflowSupport.ToResult<ProjectRequirementInfo>(assigned);
        await db.SaveChangesAsync(ct);
        return ServiceResult<ProjectRequirementInfo>.Success(ProjectWorkflowSupport.MapRequirement(
            requirement, memberId => project.Members.FirstOrDefault(member => member.Id == memberId)?.UserId));
    }

    public async Task<ServiceResult<ProjectRequirementInfo>> Handle(
        CompletePersonalProjectRequirementCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ProjectRequirementInfo>.Unauthorized();
        var project = await ProjectWorkflowSupport.LoadPersonalProject(db, command.ProjectId, ct);
        if (project is null) return ServiceResult<ProjectRequirementInfo>.NotFound();
        var requirement = project.Project.Milestones.SelectMany(milestone => milestone.Requirements)
            .SingleOrDefault(item => item.Id == command.RequirementId);
        if (requirement is null) return ServiceResult<ProjectRequirementInfo>.NotFound("Không tìm thấy yêu cầu.");
        var completed = project.CompleteRequirement(userId, command.RequirementId);
        if (!completed.IsSuccess) return ProjectWorkflowSupport.ToResult<ProjectRequirementInfo>(completed);
        await db.SaveChangesAsync(ct);
        return ServiceResult<ProjectRequirementInfo>.Success(ProjectWorkflowSupport.MapRequirement(
            requirement, memberId => project.Members.FirstOrDefault(member => member.Id == memberId)?.UserId));
    }

    private async Task<Skill?> LoadTechnology(Guid? technologySkillId, CancellationToken ct) =>
        technologySkillId is { } id
            ? await db.Skills.SingleOrDefaultAsync(skill => skill.Id == id, ct)
            : null;
}
