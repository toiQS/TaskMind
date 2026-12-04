using MediatR;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Organizations;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

public sealed class UpdateJobPostingHandler : IRequestHandler<UpdateJobPostingCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public UpdateJobPostingHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult> Handle(UpdateJobPostingCommand command, CancellationToken ct)
    {
        var posting = await _db.JobPostings.Include(item => item.RequiredSkills)
            .SingleOrDefaultAsync(item => item.Id == command.JobPostingId, ct);
        if (posting is null) return ServiceResult.NotFound("Không tìm thấy tin tuyển dụng.");
        if (await RecruitmentRules.GetOwnedCompany(_db, _session, posting.CompanyId, ct) is null)
            return ServiceResult.Forbidden("Chỉ quản trị viên của công ty sở hữu tin mới có thể cập nhật.");
        if (!await RecruitmentRules.SkillIdsExist(_db, command.Request.RequiredSkillIds, ct))
            return ServiceResult.Failure("Một hoặc nhiều kỹ năng không tồn tại hoặc chưa được duyệt.");
        var result = posting.UpdateDraft(command.Request.Title, command.Request.RequiredSkillIds);
        if (!result.IsSuccess) return ServiceResult.Failure(result.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã cập nhật tin tuyển dụng.");
    }
}
