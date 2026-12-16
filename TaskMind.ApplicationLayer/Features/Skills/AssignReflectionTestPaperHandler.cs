using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Handles the workflow to assign a test paper to a skill reflection request.</summary>
public sealed class AssignReflectionTestPaperHandler :
    IRequestHandler<AssignReflectionTestPaperCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public AssignReflectionTestPaperHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to assign a test paper to a skill reflection request.</summary>
    public async Task<ServiceResult> Handle(AssignReflectionTestPaperCommand command, CancellationToken ct)
    {
        var actor = await SkillWorkflowRules.GetActiveAccount(_db, _session, ct);
        var request = await _db.CompanySkillReflectionRequests.SingleOrDefaultAsync(item => item.Id == command.RequestId, ct);
        if (request is null) return ServiceResult.NotFound("Không tìm thấy yêu cầu phản ánh kỹ năng.");
        if (actor is null || !await SkillWorkflowRules.CanManageCompanyReflection(
                _db, actor, request.CompanyId, request.ProjectId, ct))
            return ServiceResult.Forbidden("Không có quyền gán bài kiểm tra cho yêu cầu này.");
        var paper = await _db.TestPapers.SingleOrDefaultAsync(item =>
            item.Id == command.TestPaperId && item.OwnerType == TestOwnerType.Company &&
            item.OwnerId == request.CompanyId, ct);
        if (paper is null) return ServiceResult.NotFound("Không tìm thấy bài kiểm tra thuộc công ty.");
        var result = request.AssignTestPaper(paper);
        if (!result.IsSuccess) return ServiceResult.Failure(result.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã gán bài kiểm tra xác minh.");
    }
}
