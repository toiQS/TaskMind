using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Billing;

public sealed record GetAdminDashboardQuery : IRequest<ServiceResult<AdminDashboardDto>>;

public sealed class GetAdminDashboardHandler
    : IRequestHandler<GetAdminDashboardQuery, ServiceResult<AdminDashboardDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public GetAdminDashboardHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<AdminDashboardDto>> Handle(
        GetAdminDashboardQuery query, CancellationToken ct)
    {
        if (await AdminDashboardRules.GetAdmin(_db, _session, ct) is null)
            return ServiceResult<AdminDashboardDto>.Forbidden();

        var projects = await AdminDashboardRules.GetProjectCounts(_db, ct);
        var result = new AdminDashboardDto(
            await _db.Companies.CountAsync(item => item.IsVerified, ct),
            await _db.Companies.CountAsync(item => !item.IsVerified && item.Status == EntityStatus.Paused, ct),
            await _db.Schools.CountAsync(item => item.IsVerified, ct),
            await _db.Schools.CountAsync(item => !item.IsVerified && item.Status == EntityStatus.Paused, ct),
            await _db.Users.CountAsync(ct),
            await _db.Staffs.CountAsync(ct),
            await _db.Students.CountAsync(ct),
            await _db.Teachers.CountAsync(ct),
            projects,
            await _db.ExchangeContracts.CountAsync(item => item.ContractStatus == ExchangeStatus.Active, ct),
            await AdminDashboardRules.GetRecentInvoices(_db, 10, ct));
        return ServiceResult<AdminDashboardDto>.Success(result);
    }
}
