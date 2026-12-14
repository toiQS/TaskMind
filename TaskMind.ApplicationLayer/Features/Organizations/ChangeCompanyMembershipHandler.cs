using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Handles company membership changes.</summary>
public sealed class ChangeCompanyMembershipHandler : IRequestHandler<ChangeCompanyMembershipCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public ChangeCompanyMembershipHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to change company membership.</summary>
    public Task<ServiceResult> Handle(ChangeCompanyMembershipCommand command, CancellationToken ct) =>
        OrganizationRules.ChangeMembership(_db, _session, command.CompanyId, command.Package, true, ct);
}
