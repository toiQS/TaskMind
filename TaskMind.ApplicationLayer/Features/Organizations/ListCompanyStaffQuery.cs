using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a query to list company staff.</summary>
public sealed record ListCompanyStaffQuery(Guid CompanyId, string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<OrganizationMembersPageDto>>;

/// <summary>Handles the company staff listing workflow.</summary>
public sealed class ListCompanyStaffHandler :
    IRequestHandler<ListCompanyStaffQuery, ServiceResult<OrganizationMembersPageDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ListCompanyStaffHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Retrieves data for the query to list company staff.</summary>
    public async Task<ServiceResult<OrganizationMembersPageDto>> Handle(
        ListCompanyStaffQuery query, CancellationToken ct)
    {
        if (!OrganizationRules.TryPaging(query.Page, query.PageSize, out var skip))
            return ServiceResult<OrganizationMembersPageDto>.Failure("Page phải từ 1 trở lên và PageSize phải từ 1 đến 100.");
        var status = query.Status?.Trim();
        if (!string.IsNullOrEmpty(status) &&
            !status.Equals("Active", StringComparison.OrdinalIgnoreCase) &&
            !status.Equals("Inactive", StringComparison.OrdinalIgnoreCase))
            return ServiceResult<OrganizationMembersPageDto>.Failure("Trạng thái nhân sự không hợp lệ.");
        var admin = await OrganizationRules.GetCurrentAccount(_db, _session, ct) as AdminCompany;
        if (admin is not { IsVerified: true, Status: EntityStatus.Active } ||
            admin.CompanyId != query.CompanyId ||
            !await _db.Companies.AnyAsync(item => item.Id == query.CompanyId &&
                item.IsVerified && item.Status == EntityStatus.Active, ct))
            return ServiceResult<OrganizationMembersPageDto>.Forbidden("Chỉ Admin của công ty mới có quyền xem danh sách nhân sự.");

        var staff = _db.Staffs.AsNoTracking().Where(item => item.CompanyId == query.CompanyId);
        if (string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase))
            staff = staff.Where(item => item.IsActive);
        else if (string.Equals(status, "Inactive", StringComparison.OrdinalIgnoreCase))
            staff = staff.Where(item => !item.IsActive);
        var total = await staff.CountAsync(ct);
        var rows = await staff.Include(item => item.Profile)
            .OrderByDescending(item => item.IsActive)
            .ThenBy(item => item.Profile.LastName)
            .ThenBy(item => item.Profile.FirstName)
            .Skip(skip).Take(query.PageSize)
            .Select(item => new OrganizationMemberDto(
                item.Id, item.LinkedUserId, item.Profile.FirstName, item.Profile.LastName,
                item.Profile.NickName, item.Profile.Email, item.IsActive, item.CreatedAtUtc, item.LeftAtUtc,
                item.CanManageRecruitment, item.DepartmentRole.ToString()))
            .ToArrayAsync(ct);
        return ServiceResult<OrganizationMembersPageDto>.Success(
            new OrganizationMembersPageDto(rows, query.Page, query.PageSize, total));
    }
}
