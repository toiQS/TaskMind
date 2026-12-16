using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Handles the workflow to link an assessment submission to a skill reflection request.</summary>
public sealed class LinkReflectionAssessmentSubmissionHandler :
    IRequestHandler<LinkReflectionAssessmentSubmissionCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public LinkReflectionAssessmentSubmissionHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to link an assessment submission to a skill reflection request.</summary>
    public async Task<ServiceResult> Handle(LinkReflectionAssessmentSubmissionCommand command, CancellationToken ct)
    {
        var account = await SkillAccountResolver.ResolveAsync(_db, _session, ct);
        if (!account.IsSuccess || account.Data is null) return ServiceResult.Forbidden(account.Message);
        var request = await _db.CompanySkillReflectionRequests.SingleOrDefaultAsync(
            item => item.Id == command.RequestId && item.UserId == account.Data.UserId, ct);
        if (request is null) return ServiceResult.NotFound("Không tìm thấy yêu cầu phản ánh của bạn.");
        if (await _db.SkillLevelUpRequests.AnyAsync(item => item.SubmissionId == command.SubmissionId, ct) ||
            await _db.CompanySkillReflectionRequests.AnyAsync(item =>
                item.VerificationSubmissionId == command.SubmissionId, ct))
            return ServiceResult.Failure("Bài nộp đã được liên kết với một yêu cầu kỹ năng khác.");
        var submission = await _db.Submissions.SingleOrDefaultAsync(item => item.Id == command.SubmissionId, ct);
        if (submission is null) return ServiceResult.NotFound("Không tìm thấy bài nộp.");
        var result = request.LinkVerificationSubmission(submission);
        if (!result.IsSuccess) return ServiceResult.Failure(result.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã liên kết bài nộp với yêu cầu phản ánh.");
    }
}
