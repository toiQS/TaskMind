using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.CompanyGroups;
using TaskMind.DomainLayers.Entities.ProjectGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Projects;

public sealed class CompanyProjectWorkflowHandlers(
    IApplicationDbContext db, ICurrentSessionProvider session) :
    IRequestHandler<ListCompanyProjectMembersQuery, ServiceResult<IReadOnlyList<CompanyProjectMemberInfo>>>,
    IRequestHandler<ListCompanyProjectMilestonesQuery, ServiceResult<IReadOnlyList<ProjectMilestoneInfo>>>,
    IRequestHandler<AddCompanyProjectMemberCommand, ServiceResult<CompanyProjectMemberInfo>>,
    IRequestHandler<RemoveCompanyProjectMemberCommand, ServiceResult>,
    IRequestHandler<ChangeCompanyProjectMemberRoleCommand, ServiceResult<CompanyProjectMemberInfo>>,
    IRequestHandler<ChangeCompanyProjectOwnerCommand, ServiceResult<CompanyProjectMemberInfo>>,
    IRequestHandler<AddCompanyProjectMilestoneCommand, ServiceResult<ProjectMilestoneInfo>>,
    IRequestHandler<AddCompanyProjectRequirementCommand, ServiceResult<ProjectRequirementInfo>>,
    IRequestHandler<AssignCompanyProjectRequirementCommand, ServiceResult<ProjectRequirementInfo>>,
    IRequestHandler<CompleteCompanyProjectRequirementCommand, ServiceResult<ProjectRequirementInfo>>
{
    public async Task<ServiceResult<IReadOnlyList<CompanyProjectMemberInfo>>> Handle(
        ListCompanyProjectMembersQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<IReadOnlyList<CompanyProjectMemberInfo>>.Unauthorized();
        var company = await Load(query.CompanyId, query.CompanyProjectId, ct);
        var project = ProjectWorkflowSupport.FindCompanyProject(company, query.CompanyProjectId);
        if (company is null || project is null)
            return ServiceResult<IReadOnlyList<CompanyProjectMemberInfo>>.NotFound();
        if (!ProjectWorkflowSupport.CanReadCompanyProject(company, project, userId))
            return ServiceResult<IReadOnlyList<CompanyProjectMemberInfo>>.Forbidden();
        return ServiceResult<IReadOnlyList<CompanyProjectMemberInfo>>.Success(
            project.Members.Select(member => ProjectWorkflowSupport.Map(member)).ToArray());
    }

    public async Task<ServiceResult<IReadOnlyList<ProjectMilestoneInfo>>> Handle(
        ListCompanyProjectMilestonesQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<IReadOnlyList<ProjectMilestoneInfo>>.Unauthorized();
        var company = await Load(query.CompanyId, query.CompanyProjectId, ct);
        var project = ProjectWorkflowSupport.FindCompanyProject(company, query.CompanyProjectId);
        if (company is null || project is null)
            return ServiceResult<IReadOnlyList<ProjectMilestoneInfo>>.NotFound();
        if (!ProjectWorkflowSupport.CanReadCompanyProject(company, project, userId))
            return ServiceResult<IReadOnlyList<ProjectMilestoneInfo>>.Forbidden();
        return ServiceResult<IReadOnlyList<ProjectMilestoneInfo>>.Success(
            ProjectWorkflowSupport.MapMilestones(project));
    }

    public async Task<ServiceResult<CompanyProjectMemberInfo>> Handle(
        AddCompanyProjectMemberCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<CompanyProjectMemberInfo>.Unauthorized();
        var company = await Load(command.CompanyId, command.CompanyProjectId, ct);
        if (company is null)
            return ServiceResult<CompanyProjectMemberInfo>.NotFound("Không tìm thấy dự án công ty.");
        var result = company.AddProjectMember(
            userId, command.CompanyProjectId, command.UserId, command.Role);
        if (!result.IsSuccess) return ProjectWorkflowSupport.ToResult<CompanyProjectMemberInfo>(result);
        await db.SaveChangesAsync(ct);
        var project = company.Projects.Single(item => item.Id == command.CompanyProjectId);
        var member = project.Members.Single(item =>
            item.IsActive && item.CompanyMember.UserId == command.UserId);
        return ServiceResult<CompanyProjectMemberInfo>.Success(ProjectWorkflowSupport.Map(member));
    }

    public async Task<ServiceResult> Handle(RemoveCompanyProjectMemberCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult.Unauthorized();
        var company = await Load(command.CompanyId, command.CompanyProjectId, ct);
        if (company is null) return ServiceResult.NotFound("Không tìm thấy dự án công ty.");
        var result = company.RemoveProjectMember(userId, command.CompanyProjectId, command.ProjectMemberId);
        if (!result.IsSuccess) return result;
        await db.SaveChangesAsync(ct);
        return result;
    }

    public async Task<ServiceResult<CompanyProjectMemberInfo>> Handle(
        ChangeCompanyProjectMemberRoleCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<CompanyProjectMemberInfo>.Unauthorized();
        var company = await Load(command.CompanyId, command.CompanyProjectId, ct);
        if (company is null)
            return ServiceResult<CompanyProjectMemberInfo>.NotFound("Không tìm thấy dự án công ty.");
        var result = company.ChangeProjectRole(
            userId, command.CompanyProjectId, command.ProjectMemberId, command.Role);
        if (!result.IsSuccess) return ProjectWorkflowSupport.ToResult<CompanyProjectMemberInfo>(result);
        await db.SaveChangesAsync(ct);
        var member = ProjectWorkflowSupport.FindCompanyProject(company, command.CompanyProjectId)!
            .Members.Single(item => item.Id == command.ProjectMemberId);
        return ServiceResult<CompanyProjectMemberInfo>.Success(ProjectWorkflowSupport.Map(member));
    }

    public async Task<ServiceResult<CompanyProjectMemberInfo>> Handle(
        ChangeCompanyProjectOwnerCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<CompanyProjectMemberInfo>.Unauthorized();
        var company = await Load(command.CompanyId, command.CompanyProjectId, ct);
        if (company is null)
            return ServiceResult<CompanyProjectMemberInfo>.NotFound("Không tìm thấy dự án công ty.");
        var result = company.ChangeProjectOwner(userId, command.CompanyProjectId, command.ProjectMemberId);
        if (!result.IsSuccess) return ProjectWorkflowSupport.ToResult<CompanyProjectMemberInfo>(result);
        await db.SaveChangesAsync(ct);
        var member = ProjectWorkflowSupport.FindCompanyProject(company, command.CompanyProjectId)!
            .Members.Single(item => item.Id == command.ProjectMemberId);
        return ServiceResult<CompanyProjectMemberInfo>.Success(ProjectWorkflowSupport.Map(member));
    }

    public async Task<ServiceResult<ProjectMilestoneInfo>> Handle(
        AddCompanyProjectMilestoneCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ProjectMilestoneInfo>.Unauthorized();
        var company = await Load(command.CompanyId, command.CompanyProjectId, ct);
        if (company is null) return ServiceResult<ProjectMilestoneInfo>.NotFound();
        var project = ProjectWorkflowSupport.FindCompanyProject(company, command.CompanyProjectId)!;
        var priorIds = project.Project.Milestones.Select(milestone => milestone.Id).ToHashSet();
        var result = company.AddMilestone(
            userId, command.CompanyProjectId, command.Title, command.DueAtUtc);
        if (!result.IsSuccess) return ProjectWorkflowSupport.ToResult<ProjectMilestoneInfo>(result);
        await db.SaveChangesAsync(ct);
        var milestone = project.Project.Milestones.Single(item => !priorIds.Contains(item.Id));
        return ServiceResult<ProjectMilestoneInfo>.Success(
            ProjectWorkflowSupport.MapMilestone(milestone, memberId =>
                project.Members.FirstOrDefault(member => member.Id == memberId)?.CompanyMember.UserId));
    }

    public async Task<ServiceResult<ProjectRequirementInfo>> Handle(
        AddCompanyProjectRequirementCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ProjectRequirementInfo>.Unauthorized();
        var company = await Load(command.CompanyId, command.CompanyProjectId, ct);
        if (company is null) return ServiceResult<ProjectRequirementInfo>.NotFound();
        var project = ProjectWorkflowSupport.FindCompanyProject(company, command.CompanyProjectId)!;
        var milestone = project.Project.Milestones.SingleOrDefault(item => item.Id == command.MilestoneId);
        if (milestone is null) return ServiceResult<ProjectRequirementInfo>.NotFound("Không tìm thấy mốc dự án.");
        var technology = await LoadTechnology(command.TechnologySkillId, ct);
        if (command.TechnologySkillId is not null && technology is null)
            return ServiceResult<ProjectRequirementInfo>.NotFound("Không tìm thấy kỹ năng công nghệ.");
        var priorIds = milestone.Requirements.Select(item => item.Id).ToHashSet();
        var result = company.AddRequirement(userId, command.CompanyProjectId, command.MilestoneId,
            command.Title, command.Weight, technology);
        if (!result.IsSuccess) return ProjectWorkflowSupport.ToResult<ProjectRequirementInfo>(result);
        await db.SaveChangesAsync(ct);
        var requirement = milestone.Requirements.Single(item => !priorIds.Contains(item.Id));
        return ServiceResult<ProjectRequirementInfo>.Success(ProjectWorkflowSupport.MapRequirement(
            requirement, memberId =>
                project.Members.FirstOrDefault(member => member.Id == memberId)?.CompanyMember.UserId));
    }

    public async Task<ServiceResult<ProjectRequirementInfo>> Handle(
        AssignCompanyProjectRequirementCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ProjectRequirementInfo>.Unauthorized();
        var company = await Load(command.CompanyId, command.CompanyProjectId, ct);
        if (company is null) return ServiceResult<ProjectRequirementInfo>.NotFound();
        var project = ProjectWorkflowSupport.FindCompanyProject(company, command.CompanyProjectId)!;
        var requirement = project.Project.Milestones.SelectMany(milestone => milestone.Requirements)
            .SingleOrDefault(item => item.Id == command.RequirementId);
        if (requirement is null) return ServiceResult<ProjectRequirementInfo>.NotFound("Không tìm thấy yêu cầu.");
        var result = company.AssignRequirement(userId, command.CompanyProjectId,
            command.RequirementId, command.ProjectMemberId);
        if (!result.IsSuccess) return ProjectWorkflowSupport.ToResult<ProjectRequirementInfo>(result);
        await db.SaveChangesAsync(ct);
        return ServiceResult<ProjectRequirementInfo>.Success(ProjectWorkflowSupport.MapRequirement(
            requirement, memberId =>
                project.Members.FirstOrDefault(member => member.Id == memberId)?.CompanyMember.UserId));
    }

    public async Task<ServiceResult<ProjectRequirementInfo>> Handle(
        CompleteCompanyProjectRequirementCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ProjectRequirementInfo>.Unauthorized();
        var company = await Load(command.CompanyId, command.CompanyProjectId, ct);
        if (company is null) return ServiceResult<ProjectRequirementInfo>.NotFound();
        var project = ProjectWorkflowSupport.FindCompanyProject(company, command.CompanyProjectId)!;
        var requirement = project.Project.Milestones.SelectMany(milestone => milestone.Requirements)
            .SingleOrDefault(item => item.Id == command.RequirementId);
        if (requirement is null) return ServiceResult<ProjectRequirementInfo>.NotFound("Không tìm thấy yêu cầu.");
        var result = company.CompleteRequirement(userId, command.CompanyProjectId, command.RequirementId);
        if (!result.IsSuccess) return ProjectWorkflowSupport.ToResult<ProjectRequirementInfo>(result);
        await db.SaveChangesAsync(ct);
        return ServiceResult<ProjectRequirementInfo>.Success(ProjectWorkflowSupport.MapRequirement(
            requirement, memberId =>
                project.Members.FirstOrDefault(member => member.Id == memberId)?.CompanyMember.UserId));
    }

    private Task<Company?> Load(Guid companyId, Guid companyProjectId, CancellationToken ct) =>
        ProjectWorkflowSupport.LoadCompany(db, companyId, companyProjectId, ct);

    private async Task<Skill?> LoadTechnology(Guid? skillId, CancellationToken ct) =>
        skillId is { } id ? await db.Skills.SingleOrDefaultAsync(skill => skill.Id == id, ct) : null;
}
