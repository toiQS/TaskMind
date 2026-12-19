using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Carries project milestone requirement data returned by application operations.</summary>
public sealed record ProjectMilestoneRequirementDto(
    Guid Id,
    string Title,
    int Weight,
    Guid? AssigneeAccountId,
    bool IsCompleted);

/// <summary>Carries project milestone data returned by application operations.</summary>
public sealed record ProjectMilestoneDto(
    Guid Id,
    string Title,
    DateTimeOffset? DueAtUtc,
    int ProgressPercent,
    int TotalWeight,
    int CompletedWeight,
    IReadOnlyCollection<ProjectMilestoneRequirementDto> Requirements);

/// <summary>Carries project progress data returned by application operations.</summary>
public sealed record ProjectProgressDto(
    Guid ProjectId,
    int ProgressPercent,
    IReadOnlyCollection<ProjectMilestoneDto> Milestones);

/// <summary>Carries the fields required to create a project milestone.</summary>
public sealed record CreateProjectMilestoneRequest(
    string Title,
    DateTimeOffset? DueAtUtc,
    IReadOnlyCollection<ProjectMilestoneRequirementRequest>? Requirements = null);

/// <summary>Carries the fields required to project milestone requirement.</summary>
public sealed record ProjectMilestoneRequirementRequest(
    string Title,
    int Weight,
    Guid? AssigneeAccountId = null);

/// <summary>Carries the fields required to update a project milestone.</summary>
public sealed record UpdateProjectMilestoneRequest(string Title, DateTimeOffset? DueAtUtc);

/// <summary>Carries the fields required to add a project milestone requirement.</summary>
public sealed record AddProjectMilestoneRequirementRequest(
    string Title,
    int Weight,
    Guid? AssigneeAccountId = null,
    bool IsCompleted = false);

/// <summary>Carries the fields required to set project milestone requirement completion.</summary>
public sealed record SetProjectMilestoneRequirementCompletionRequest(bool IsCompleted);

/// <summary>Handles project progress workflows.</summary>
public sealed partial class ProjectProgressHandlers
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ProjectProgressHandlers(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }















    private Task<Project?> LoadProject(Guid projectId, CancellationToken ct) =>
        _db.Projects
            .Include(item => item.Members)
            .Include(item => item.Milestones)
            .ThenInclude(item => item.Requirements)
            .SingleOrDefaultAsync(item => item.Id == projectId, ct);

    private static ProjectMilestoneDto ToDto(ProjectMilestone milestone) => new(
        milestone.Id,
        milestone.Title,
        milestone.DueAtUtc,
        milestone.ProgressPercent,
        milestone.TotalWeight,
        milestone.CompletedWeight,
        milestone.Requirements.OrderBy(item => item.Id)
            .Select(item => new ProjectMilestoneRequirementDto(
                item.Id,
                item.Title,
                item.Weight,
                item.AssigneeAccountId,
                item.IsCompleted)).ToArray());
}
