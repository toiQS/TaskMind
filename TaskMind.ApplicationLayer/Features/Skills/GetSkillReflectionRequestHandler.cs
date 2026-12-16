using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Handles the workflow to retrieve a skill reflection request.</summary>
public sealed class GetSkillReflectionRequestHandler :
    IRequestHandler<GetSkillReflectionRequestQuery, ServiceResult<SkillReflectionItemDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public GetSkillReflectionRequestHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to retrieve a skill reflection request.</summary>
    public async Task<ServiceResult<SkillReflectionItemDto>> Handle(GetSkillReflectionRequestQuery query, CancellationToken ct)
    {
        var request = await _db.CompanySkillReflectionRequests.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == query.RequestId, ct);
        if (request is null) return ServiceResult<SkillReflectionItemDto>.NotFound("Không tìm thấy yêu cầu phản ánh kỹ năng.");
        var actor = await SkillWorkflowRules.GetActiveAccount(_db, _session, ct);
        var isSystemAdmin = actor is not null &&
                            await SkillWorkflowRules.GetSystemAdmin(_db, _session, ct) is not null;
        if (actor is null || (!isSystemAdmin &&
                              !await SkillWorkflowRules.CanViewReflection(_db, actor, request, ct)))
            return ServiceResult<SkillReflectionItemDto>.Forbidden("Không có quyền xem yêu cầu phản ánh này.");
        return ServiceResult<SkillReflectionItemDto>.Success(SkillWorkflowRules.ToDto(request));
    }
}
