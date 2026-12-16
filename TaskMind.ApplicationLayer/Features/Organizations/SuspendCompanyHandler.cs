using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Handles the company suspension workflow.</summary>
public sealed class SuspendCompanyHandler : IRequestHandler<SuspendCompanyCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public SuspendCompanyHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to suspend a company.</summary>
    public Task<ServiceResult> Handle(SuspendCompanyCommand command, CancellationToken ct) =>
        OrganizationRules.ChangeStatus(_db, _session, command.CompanyId, true, true, ct);
}
