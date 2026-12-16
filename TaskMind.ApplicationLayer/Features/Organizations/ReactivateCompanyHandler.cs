using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Handles the company reactivation workflow.</summary>
public sealed class ReactivateCompanyHandler : IRequestHandler<ReactivateCompanyCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public ReactivateCompanyHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to reactivate a company.</summary>
    public Task<ServiceResult> Handle(ReactivateCompanyCommand command, CancellationToken ct) =>
        OrganizationRules.ChangeStatus(_db, _session, command.CompanyId, false, true, ct);
}
