using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Handles the project revision promotion workflow.</summary>
public sealed class PromoteProjectRevisionHandler
    : IRequestHandler<PromoteProjectRevisionCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public PromoteProjectRevisionHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to promote a project revision.</summary>
    public async Task<ServiceResult> Handle(PromoteProjectRevisionCommand command, CancellationToken ct)
    {
        if (!ProjectRules.TryEnum(command.Request.Environment, out ProjectEnvironmentType? target) ||
            target is null || target == ProjectEnvironmentType.Dev)
            return ServiceResult.Failure("Chỉ có thể thăng cấp revision sang Test hoặc Product.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (actor is null) return ServiceResult.Forbidden();
        var project = await _db.Projects.SingleOrDefaultAsync(item => item.Id == command.ProjectId, ct);
        if (project is null) return ServiceResult.NotFound("Không tìm thấy dự án.");
        if (project.ProjectStatus != ProjectStatus.InProgress)
            return ServiceResult.Failure("Chỉ có thể thăng cấp revision khi dự án đang thực hiện.");
        var member = await ProjectResourceRules.GetActiveMember(_db, project.Id, actor.Id, ct);
        if (member is null) return ServiceResult.Forbidden();
        var repository = await _db.ProjectRepositories.Include(item => item.Environments)
            .SingleOrDefaultAsync(item => item.ProjectId == project.Id, ct);
        if (repository is null) return ServiceResult.NotFound("Dự án chưa có kho tài nguyên.");
        var source = target == ProjectEnvironmentType.Test
            ? ProjectEnvironmentType.Dev
            : ProjectEnvironmentType.Test;
        if (repository.GetEnvironment(source)?.CurrentRevisionId != command.Request.RevisionId)
            return ServiceResult.Failure($"Revision phải là phiên bản hiện tại của môi trường {source}.");
        var revision = await _db.ProjectRevisions.Include(item => item.Reviews)
            .SingleOrDefaultAsync(item => item.Id == command.Request.RevisionId &&
                                          item.ProjectId == project.Id, ct);
        if (revision is null) return ServiceResult.NotFound("Không tìm thấy revision.");
        if (revision.IsRedacted) return ServiceResult.Failure("Không thể thăng cấp revision đã bị che.");
        if (target == ProjectEnvironmentType.Test)
        {
            if (member.Role is not (ProjectRole.Owner or ProjectRole.ProjectManager))
                return ServiceResult.Forbidden("Chỉ Owner hoặc Project Manager được thăng cấp Dev sang Test.");
            if (!revision.HasApprovedReview || revision.HasRejectedReview)
                return ServiceResult.Failure("Cần có review được duyệt và không có review bị từ chối trước khi thăng cấp sang Test.");
        }
        else
        {
            if (member.Role is not (ProjectRole.Owner or ProjectRole.TechnicalLeader))
                return ServiceResult.Forbidden("Chỉ Owner hoặc TechnicalLeader được thăng cấp Test sang Product.");
            if (revision.HasRejectedReview ||
                !revision.HasApprovedReviewFrom(ProjectRole.QaQc) ||
                !(revision.HasApprovedReviewFrom(ProjectRole.Owner) ||
                  revision.HasApprovedReviewFrom(ProjectRole.TechnicalLeader)))
                return ServiceResult.Failure("Product cần review duyệt từ QA/QC và Owner hoặc TechnicalLeader, đồng thời không có review bị từ chối.");
        }
        if (repository.GetEnvironment(target.Value)?.CurrentRevisionId == revision.Id)
            return ServiceResult.Failure("Revision này đã ở môi trường đích.");
        var promoted = repository.Promote(revision.Id, target.Value, actor.Id);
        if (!promoted.IsSuccess) return ServiceResult.Failure(promoted.Message);
        var record = RevisionPromotion.Create(repository.Id, revision.Id, actor.Id, target.Value);
        if (!record.IsSuccess || record.Data is null) return ServiceResult.Failure(record.Message);
        _db.RevisionPromotions.Add(record.Data);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Failure("Môi trường vừa được cập nhật; hãy tải lại trạng thái kho.");
        }
        return ServiceResult.Success($"Đã thăng cấp revision sang {target}.");
    }
}
