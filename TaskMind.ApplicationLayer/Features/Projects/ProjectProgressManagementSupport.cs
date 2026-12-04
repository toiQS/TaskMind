using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record ProjectMilestoneRequirementDto(
    Guid Id,
    string Title,
    int Weight,
    Guid? AssigneeAccountId,
    bool IsCompleted);

public sealed record ProjectMilestoneDto(
    Guid Id,
    string Title,
    DateTimeOffset? DueAtUtc,
    int ProgressPercent,
    int TotalWeight,
    int CompletedWeight,
    IReadOnlyCollection<ProjectMilestoneRequirementDto> Requirements);

public sealed record ProjectProgressDto(
    Guid ProjectId,
    int ProgressPercent,
    IReadOnlyCollection<ProjectMilestoneDto> Milestones);

public sealed record CreateProjectMilestoneRequest(
    string Title,
    DateTimeOffset? DueAtUtc,
    IReadOnlyCollection<ProjectMilestoneRequirementRequest>? Requirements = null);

public sealed record ProjectMilestoneRequirementRequest(
    string Title,
    int Weight,
    Guid? AssigneeAccountId = null);

public sealed record UpdateProjectMilestoneRequest(string Title, DateTimeOffset? DueAtUtc);

public sealed record AddProjectMilestoneRequirementRequest(
    string Title,
    int Weight,
    Guid? AssigneeAccountId = null);

public sealed record SetProjectMilestoneRequirementCompletionRequest(bool IsCompleted);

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
