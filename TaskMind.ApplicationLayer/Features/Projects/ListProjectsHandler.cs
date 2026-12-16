using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Handles the projects listing workflow.</summary>
public sealed class ListProjectsHandler : IRequestHandler<ListProjectsQuery, ServiceResult<ProjectPageDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public ListProjectsHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Retrieves data for the query to list projects.</summary>
    public async Task<ServiceResult<ProjectPageDto>> Handle(ListProjectsQuery query, CancellationToken ct)
    {
        if (!ProjectRules.TryPaging(query.Page, query.PageSize, out var skip))
            return ServiceResult<ProjectPageDto>.Failure("Page hoặc PageSize không hợp lệ.");
        if (!ProjectRules.TryEnum(query.Source, out ProjectSourceType? source) ||
            !ProjectRules.TryEnum(query.Status, out ProjectStatus? status))
            return ServiceResult<ProjectPageDto>.Failure("Nguồn hoặc trạng thái dự án không hợp lệ.");

        var current = await ProjectRules.GetActiveAccount(_db, _session, ct);

        var projects = _db.Projects.AsNoTracking().Include(item => item.Members).AsQueryable();
        if (source.HasValue) projects = projects.Where(item => item.SourceType == source.Value);
        if (status.HasValue) projects = projects.Where(item => item.ProjectStatus == status.Value);
        if (query.OnlyOwnedByCurrentUser)
        {
            if (current is null)
                return ServiceResult<ProjectPageDto>.Unauthorized("Cần đăng nhập để xem dự án cá nhân.");

            var accountId = current.Id;
            projects = projects.Where(item => item.Members.Any(member =>
                member.AccountId == accountId &&
                member.LeftAt == null &&
                member.Role == ProjectRole.Owner));
        }
        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            var keyword = query.Keyword.Trim().ToUpperInvariant();
            projects = projects.Where(item =>
                item.Title.ToUpper().Contains(keyword) || item.Description.ToUpper().Contains(keyword));
        }

        var all = await projects.ToListAsync(ct);
        var visible = new List<Project>();
        foreach (var project in all)
        {
            if (await ProjectRules.CanManage(_db, current, project, ct))
            {
                visible.Add(project);
                continue;
            }
            if (project.ProjectStatus != ProjectStatus.InProgress)
                continue;
            if (project.SourceType == ProjectSourceType.Company &&
                !await _db.Companies.AnyAsync(company =>
                    company.Id == project.OwningEntityId &&
                    company.IsVerified &&
                    company.Status == EntityStatus.Active, ct))
                continue;
            if (project.SourceType == ProjectSourceType.School &&
                !await _db.Schools.AnyAsync(school =>
                    school.Id == project.OwningEntityId &&
                    school.IsVerified &&
                    school.Status == EntityStatus.Active, ct))
                continue;
            visible.Add(project);
        }

        var items = visible.OrderByDescending(item => item.CreateAt).ThenBy(item => item.Id)
            .Skip(skip).Take(query.PageSize)
            .Select(ProjectRules.ToDto)
            .ToArray();
        return ServiceResult<ProjectPageDto>.Success(
            new ProjectPageDto(items, query.Page, query.PageSize, visible.Count));
    }
}
