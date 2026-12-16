using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Handles the workflow to accept or reject a skill reflection request.</summary>
public sealed class ReviewSkillReflectionRequestHandler :
    IRequestHandler<ReviewSkillReflectionRequestCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ReviewSkillReflectionRequestHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to accept or reject a skill reflection request.</summary>
    public async Task<ServiceResult> Handle(ReviewSkillReflectionRequestCommand command, CancellationToken ct)
    {
        var admin = await SkillWorkflowRules.GetSystemAdmin(_db, _session, ct);
        if (admin is null) return ServiceResult.Forbidden("Chỉ Admin hệ thống mới có quyền xét duyệt yêu cầu Down.");
        var request = await _db.CompanySkillReflectionRequests.SingleOrDefaultAsync(item => item.Id == command.RequestId, ct);
        if (request is null) return ServiceResult.NotFound("Không tìm thấy yêu cầu phản ánh kỹ năng.");
        var result = command.Accept
            ? request.AdminAccept(admin.Id)
            : request.AdminDismiss(command.Reason ?? string.Empty);
        if (!result.IsSuccess) return ServiceResult.Failure(result.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success(command.Accept
            ? "Đã chấp nhận xử lý yêu cầu; nhân sự cần hoàn thành xác minh."
            : "Đã từ chối yêu cầu phản ánh.");
    }
}
