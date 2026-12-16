using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Handles the school suspension workflow.</summary>
public sealed class SuspendSchoolHandler : IRequestHandler<SuspendSchoolCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public SuspendSchoolHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to suspend a school.</summary>
    public Task<ServiceResult> Handle(SuspendSchoolCommand command, CancellationToken ct) =>
        OrganizationRules.ChangeStatus(_db, _session, command.SchoolId, true, false, ct);
}
