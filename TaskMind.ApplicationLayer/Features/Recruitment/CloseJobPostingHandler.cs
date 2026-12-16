using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Handles the workflow to close a job posting to applications.</summary>
public sealed class CloseJobPostingHandler : IRequestHandler<CloseJobPostingCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public CloseJobPostingHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to close a job posting to applications.</summary>
    public async Task<ServiceResult> Handle(CloseJobPostingCommand command, CancellationToken ct)
    {
        var posting = await _db.JobPostings.SingleOrDefaultAsync(item => item.Id == command.JobPostingId, ct);
        if (posting is null) return ServiceResult.NotFound("Không tìm thấy tin tuyển dụng.");
        if (await RecruitmentRules.GetRecruitingCompany(_db, _session, posting.CompanyId, ct) is null)
            return ServiceResult.Forbidden("Chỉ quản trị viên của công ty sở hữu tin mới có thể đóng tin.");
        var closed = posting.Close();
        if (!closed.IsSuccess) return ServiceResult.Failure(closed.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã đóng tin tuyển dụng.");
    }
}
