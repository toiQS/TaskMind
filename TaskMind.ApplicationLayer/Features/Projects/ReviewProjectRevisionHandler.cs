using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Handles the project revision review workflow.</summary>
public sealed class ReviewProjectRevisionHandler
    : IRequestHandler<ReviewProjectRevisionCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public ReviewProjectRevisionHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to review a project revision.</summary>
    public async Task<ServiceResult> Handle(ReviewProjectRevisionCommand command, CancellationToken ct)
    {
        if (!ProjectRules.TryEnum(command.Request.Result, out RevisionReviewResult? reviewResult) ||
            reviewResult is null)
            return ServiceResult.Failure("Kết quả review không hợp lệ.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (actor is null) return ServiceResult.Forbidden();
        var project = await _db.Projects.SingleOrDefaultAsync(item => item.Id == command.ProjectId, ct);
        if (project is null) return ServiceResult.NotFound("Không tìm thấy dự án.");
        if (project.ProjectStatus != ProjectStatus.InProgress)
            return ServiceResult.Failure("Chỉ có thể review revision khi dự án đang thực hiện.");
        var member = await ProjectResourceRules.GetActiveMember(_db, project.Id, actor.Id, ct);
        if (member is null) return ServiceResult.Forbidden();
        var revision = await _db.ProjectRevisions.Include(item => item.Reviews)
            .SingleOrDefaultAsync(item => item.Id == command.RevisionId && item.ProjectId == project.Id, ct);
        if (revision is null) return ServiceResult.NotFound("Không tìm thấy revision.");
        var result = revision.Review(actor.Id, member.Role, reviewResult.Value, command.Request.Comment);
        if (!result.IsSuccess) return ServiceResult.Failure(result.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã ghi nhận review.");
    }
}
