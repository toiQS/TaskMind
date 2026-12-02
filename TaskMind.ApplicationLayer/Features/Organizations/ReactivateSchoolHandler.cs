using MediatR;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.ObjectValues;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed class ReactivateSchoolHandler : IRequestHandler<ReactivateSchoolCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public ReactivateSchoolHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public Task<ServiceResult> Handle(ReactivateSchoolCommand command, CancellationToken ct) =>
        OrganizationRules.ChangeStatus(_db, _session, command.SchoolId, false, false, ct);
}
