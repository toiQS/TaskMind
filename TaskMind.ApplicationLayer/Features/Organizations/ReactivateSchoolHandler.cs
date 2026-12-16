using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Handles the school reactivation workflow.</summary>
public sealed class ReactivateSchoolHandler : IRequestHandler<ReactivateSchoolCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public ReactivateSchoolHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to reactivate a school.</summary>
    public Task<ServiceResult> Handle(ReactivateSchoolCommand command, CancellationToken ct) =>
        OrganizationRules.ChangeStatus(_db, _session, command.SchoolId, false, false, ct);
}
