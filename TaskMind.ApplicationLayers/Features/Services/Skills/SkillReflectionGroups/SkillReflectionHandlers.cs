using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.AssessmentGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Skills;

public sealed partial class SkillReflectionHandlers(IApplicationDbContext db, ICurrentSessionProvider session) :
    IRequestHandler<CreateSkillReflectionRequestCommand, ServiceResult<Guid>>,
    IRequestHandler<ListSkillReflectionRequestsQuery, ServiceResult<PageResult<SkillReflectionRequestResult>>>,
    IRequestHandler<AssignReflectionTestPaperCommand, ServiceResult>,
    IRequestHandler<ReviewSkillReflectionRequestCommand, ServiceResult>
{








    private Task<Company?> LoadCompany(Guid id, CancellationToken ct) =>
        db.Companies.Include(item => item.Members)
            .Include(item => item.Departments).ThenInclude(department => department.Members)
            .SingleOrDefaultAsync(item => item.Id == id, ct);
}
