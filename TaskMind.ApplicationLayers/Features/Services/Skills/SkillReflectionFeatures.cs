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

public sealed record SkillReflectionRequestBody(Guid SkillId, string Evidence, string Message);
public sealed record CreateSkillReflectionRequestCommand(
    Guid CompanyId, Guid StaffId, SkillReflectionRequestBody Request) : IRequest<ServiceResult<Guid>>;
public sealed record ListSkillReflectionRequestsQuery(
    Guid CompanyId, Guid? StaffId, int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<SkillReflectionRequestResult>>>;
public sealed record AssignReflectionTestPaperCommand(Guid RequestId, Guid TestPaperId)
    : IRequest<ServiceResult>;
public sealed record ReviewSkillReflectionRequestCommand(Guid RequestId, bool Approve, string? Reason)
    : IRequest<ServiceResult>;

public sealed class SkillReflectionHandlers(IApplicationDbContext db, ICurrentSessionProvider session) :
    IRequestHandler<CreateSkillReflectionRequestCommand, ServiceResult<Guid>>,
    IRequestHandler<ListSkillReflectionRequestsQuery, ServiceResult<PageResult<SkillReflectionRequestResult>>>,
    IRequestHandler<AssignReflectionTestPaperCommand, ServiceResult>,
    IRequestHandler<ReviewSkillReflectionRequestCommand, ServiceResult>
{
    public async Task<ServiceResult<Guid>> Handle(
        CreateSkillReflectionRequestCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } actorId) return ServiceResult<Guid>.Unauthorized();
        var company = await LoadCompany(command.CompanyId, ct);
        if (company is null) return ServiceResult<Guid>.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserReviewStaffSkill(actorId, command.StaffId))
            return ServiceResult<Guid>.Forbidden("Bạn không có quyền yêu cầu đánh giá kỹ năng của nhân viên này.");

        var staff = await db.Users.Include(item => item.Skills)
            .SingleOrDefaultAsync(item => item.Id == command.StaffId && item.Status == EntityStatus.Active, ct);
        if (staff is null || staff.Skills.All(item => item.SkillId != command.Request.SkillId))
            return ServiceResult<Guid>.NotFound("Nhân viên chưa có kỹ năng được yêu cầu đánh giá.");
        var skill = await db.Skills.SingleOrDefaultAsync(item =>
            item.Id == command.Request.SkillId && item.IsApproved && item.Status == EntityStatus.Active, ct);
        if (skill is null) return ServiceResult<Guid>.NotFound("Không tìm thấy kỹ năng đã được duyệt.");
        if (await db.SkillReflectionRequests.AnyAsync(item =>
                item.CompanyId == command.CompanyId && item.StaffUserId == command.StaffId &&
                item.SkillId == command.Request.SkillId && item.Progress == SkillReflectionStatus.Pending, ct))
            return ServiceResult<Guid>.Conflict("Đã có yêu cầu đánh giá đang chờ xử lý.");

        var created = SkillReflectionRequest.Create(
            command.CompanyId, command.StaffId, command.Request.SkillId, actorId,
            command.Request.Evidence, command.Request.Message);
        if (!created.IsSuccess || created.Data is null)
            return created.IsConflict
                ? ServiceResult<Guid>.Conflict(created.Message)
                : ServiceResult<Guid>.Failure(created.Message);

        db.SkillReflectionRequests.Add(created.Data);
        await db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(created.Data.Id, "Đã tạo yêu cầu đánh giá kỹ năng.");
    }

    public async Task<ServiceResult<PageResult<SkillReflectionRequestResult>>> Handle(
        ListSkillReflectionRequestsQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } actorId)
            return ServiceResult<PageResult<SkillReflectionRequestResult>>.Unauthorized();
        var company = await LoadCompany(query.CompanyId, ct);
        if (company is null)
            return ServiceResult<PageResult<SkillReflectionRequestResult>>.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserReviewStaffSkills(actorId))
            return ServiceResult<PageResult<SkillReflectionRequestResult>>.Forbidden(
                "Bạn không có quyền xem yêu cầu đánh giá kỹ năng của công ty.");

        var source = from request in db.SkillReflectionRequests.AsNoTracking()
                     join user in db.Users.AsNoTracking() on request.StaffUserId equals user.Id
                     join skill in db.Skills.AsNoTracking() on request.SkillId equals skill.Id
                     where request.CompanyId == query.CompanyId
                     select new { request, user.Profile, skill };
        if (query.StaffId is { } staffId)
            source = source.Where(item => item.request.StaffUserId == staffId);

        var (page, size) = Paging.Normalize(query.Page, query.PageSize);
        var total = await source.CountAsync(ct);
        var rows = await source.OrderByDescending(item => item.request.CreateAt)
            .Skip((page - 1) * size).Take(size).ToListAsync(ct);
        var items = rows.Select(item => new SkillReflectionRequestResult(
            item.request.Id,
            item.request.StaffUserId,
            string.Join(" ", new[] { item.Profile.FirstName, item.Profile.LastName }.Where(name => !string.IsNullOrWhiteSpace(name))),
            item.request.SkillId,
            item.skill.SkillName,
            item.request.Progress.ToString(),
            item.request.RejectionReason)).ToArray();
        return ServiceResult<PageResult<SkillReflectionRequestResult>>.Success(
            new(items, page, size, total));
    }

    public async Task<ServiceResult> Handle(AssignReflectionTestPaperCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } actorId) return ServiceResult.Unauthorized();
        var request = await db.SkillReflectionRequests.SingleOrDefaultAsync(item => item.Id == command.RequestId, ct);
        if (request is null) return ServiceResult.NotFound("Không tìm thấy yêu cầu đánh giá kỹ năng.");
        var company = await LoadCompany(request.CompanyId, ct);
        if (company is null) return ServiceResult.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserReviewStaffSkill(actorId, request.StaffUserId))
            return ServiceResult.Forbidden("Bạn không có quyền giao bài đánh giá.");

        var paper = await db.TestPapers.SingleOrDefaultAsync(item => item.Id == command.TestPaperId, ct);
        if (paper is null) return ServiceResult.NotFound("Không tìm thấy đề đánh giá.");
        var assigned = request.AssignAssessment(paper);
        if (!assigned.IsSuccess) return assigned;
        await db.SaveChangesAsync(ct);
        return assigned;
    }

    public async Task<ServiceResult> Handle(ReviewSkillReflectionRequestCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } actorId) return ServiceResult.Unauthorized();
        var request = await db.SkillReflectionRequests.SingleOrDefaultAsync(item => item.Id == command.RequestId, ct);
        if (request is null) return ServiceResult.NotFound("Không tìm thấy yêu cầu đánh giá kỹ năng.");
        var company = await LoadCompany(request.CompanyId, ct);
        if (company is null) return ServiceResult.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserReviewStaffSkill(actorId, request.StaffUserId))
            return ServiceResult.Forbidden("Bạn không có quyền xét yêu cầu đánh giá này.");

        if (command.Approve && request.AssessmentTestPaperId is { } paperId)
        {
            var passed = await db.TestAttempts.AnyAsync(item =>
                item.UserId == request.StaffUserId && item.TestPaperId == paperId &&
                item.Progress == AttemptStatus.Graded && item.IsPassed == true, ct);
            if (!passed)
                return ServiceResult.Conflict("Nhân viên chưa đạt bài đánh giá được giao.");
        }

        var result = request.Decide(command.Approve, command.Reason);
        if (!result.IsSuccess) return result;
        await db.SaveChangesAsync(ct);
        return result;
    }

    private Task<Company?> LoadCompany(Guid id, CancellationToken ct) =>
        db.Companies.Include(item => item.Members)
            .Include(item => item.Departments).ThenInclude(department => department.Members)
            .SingleOrDefaultAsync(item => item.Id == id, ct);
}
