using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Handles the project members listing workflow.</summary>
public sealed class ListProjectMembersHandler
    : IRequestHandler<ListProjectMembersQuery, ServiceResult<ProjectMemberPageDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public ListProjectMembersHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Retrieves data for the query to list project members.</summary>
    public async Task<ServiceResult<ProjectMemberPageDto>> Handle(ListProjectMembersQuery query, CancellationToken ct)
    {
        if (!ProjectRules.TryPaging(query.Page, query.PageSize, out var skip))
            return ServiceResult<ProjectMemberPageDto>.Failure("Page hoặc PageSize không hợp lệ.");
        if (!ProjectRules.TryMemberStatus(query.Status, out var memberStatus))
            return ServiceResult<ProjectMemberPageDto>.Failure("Status chỉ nhận Active, Left hoặc All.");
        var project = await _db.Projects.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == query.ProjectId, ct);
        if (project is null) return ServiceResult<ProjectMemberPageDto>.NotFound("Không tìm thấy dự án.");
        var current = await ProjectRules.GetActiveAccount(_db, _session, ct);
        var isMember = current is not null &&
                       await _db.ProjectMembers.AsNoTracking().AnyAsync(item =>
                           EF.Property<Guid>(item, "ProjectId") == project.Id &&
                           item.AccountId == current.Id &&
                           item.LeftAt == null, ct);
        if (!isMember && !await ProjectRules.CanManage(_db, current, project, ct))
            return ServiceResult<ProjectMemberPageDto>.Forbidden();

        var members = _db.ProjectMembers.AsNoTracking().Where(item => EF.Property<Guid>(item, "ProjectId") == project.Id);
        if (memberStatus == "Active") members = members.Where(item => item.LeftAt == null);
        else if (memberStatus == "Left") members = members.Where(item => item.LeftAt != null);
        var total = await members.CountAsync(ct);
        var rows = await (
                from member in members
                join account in _db.Accounts.AsNoTracking() on member.AccountId equals account.Id
                orderby member.JoinedAt, member.Id
                select new ProjectMemberDto(
                    member.Id,
                    member.AccountId,
                    account.Profile.NickName,
                    member.Role.ToString(),
                    member.LeftAt == null,
                    member.JoinedAt,
                    member.LeftAt))
            .Skip(skip).Take(query.PageSize).ToListAsync(ct);
        return ServiceResult<ProjectMemberPageDto>.Success(
            new ProjectMemberPageDto(rows, query.Page, query.PageSize, total));
    }
}
