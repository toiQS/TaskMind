using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed class ChangeSchoolMembershipHandler : IRequestHandler<ChangeSchoolMembershipCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public ChangeSchoolMembershipHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public Task<ServiceResult> Handle(ChangeSchoolMembershipCommand command, CancellationToken ct) =>
        OrganizationRules.ChangeMembership(_db, _session, command.SchoolId, command.Package, false, ct);
}
