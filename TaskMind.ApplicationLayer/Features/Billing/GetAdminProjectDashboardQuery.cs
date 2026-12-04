using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Billing;

public sealed record GetAdminProjectDashboardQuery : IRequest<ServiceResult<AdminProjectDashboardDto>>;

public sealed class GetAdminProjectDashboardHandler
    : IRequestHandler<GetAdminProjectDashboardQuery, ServiceResult<AdminProjectDashboardDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public GetAdminProjectDashboardHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<AdminProjectDashboardDto>> Handle(
        GetAdminProjectDashboardQuery query, CancellationToken ct)
    {
        if (await AdminDashboardRules.GetAdmin(_db, _session, ct) is null)
            return ServiceResult<AdminProjectDashboardDto>.Forbidden();
        return ServiceResult<AdminProjectDashboardDto>.Success(
            new AdminProjectDashboardDto(await AdminDashboardRules.GetProjectCounts(_db, ct)));
    }
}
