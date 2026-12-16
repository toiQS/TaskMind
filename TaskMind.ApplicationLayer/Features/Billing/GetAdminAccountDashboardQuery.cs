using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Represents a query that retrieves the admin account dashboard.</summary>
public sealed record GetAdminAccountDashboardQuery : IRequest<ServiceResult<AdminAccountDashboardDto>>;

/// <summary>Handles the admin account dashboard retrieval workflow.</summary>
public sealed class GetAdminAccountDashboardHandler
    : IRequestHandler<GetAdminAccountDashboardQuery, ServiceResult<AdminAccountDashboardDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public GetAdminAccountDashboardHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Retrieves data for the query to retrieve admin account dashboard.</summary>
    public async Task<ServiceResult<AdminAccountDashboardDto>> Handle(
        GetAdminAccountDashboardQuery query, CancellationToken ct)
    {
        if (await AdminDashboardRules.GetAdmin(_db, _session, ct) is null)
            return ServiceResult<AdminAccountDashboardDto>.Forbidden();
        return ServiceResult<AdminAccountDashboardDto>.Success(new AdminAccountDashboardDto(
            await _db.Users.CountAsync(ct),
            await _db.Staffs.CountAsync(ct),
            await _db.Students.CountAsync(ct),
            await _db.Teachers.CountAsync(ct)));
    }
}
