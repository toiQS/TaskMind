using MediatR;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Handles the workflow to create a company skill reflection request.</summary>
public sealed class CreateSkillReflectionRequestHandler :
    IRequestHandler<CreateSkillReflectionRequestCommand, ServiceResult<Guid>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public CreateSkillReflectionRequestHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to create a company skill reflection request.</summary>
    public async Task<ServiceResult<Guid>> Handle(CreateSkillReflectionRequestCommand command, CancellationToken ct)
    {
        if (!Enum.TryParse<SkillReflectionType>(command.Request.Type?.Trim(), true, out var type) ||
            !Enum.IsDefined(type) ||
            !string.Equals(Enum.GetName(type), command.Request.Type?.Trim(), StringComparison.OrdinalIgnoreCase))
            return ServiceResult<Guid>.Failure("Loại phản ánh kỹ năng không hợp lệ.");
        var actor = await SkillWorkflowRules.GetActiveAccount(_db, _session, ct);
        if (actor is null) return ServiceResult<Guid>.Forbidden("Không xác định được tài khoản đang hoạt động.");
        var company = await _db.Companies.AnyAsync(item =>
            item.Id == command.CompanyId && item.IsVerified && item.Status == EntityStatus.Active, ct);
        if (!company) return ServiceResult<Guid>.NotFound("Không tìm thấy công ty đang hoạt động.");
        var staff = await _db.Staffs.SingleOrDefaultAsync(item =>
            item.Id == command.StaffId && item.CompanyId == command.CompanyId &&
            item.IsActive && item.IsVerified && item.Status == EntityStatus.Active, ct);
        if (staff is null) return ServiceResult<Guid>.NotFound("Không tìm thấy nhân sự đang hoạt động của công ty.");
        if (command.Request.ProjectId.HasValue &&
            !await _db.Projects.AnyAsync(item =>
                item.Id == command.Request.ProjectId &&
                item.SourceType == ProjectSourceType.Company &&
                item.OwningEntityId == command.CompanyId, ct))
            return ServiceResult<Guid>.Failure("Dự án tham chiếu không thuộc công ty.");
        if (!await SkillWorkflowRules.CanManageCompanyReflection(
                _db, actor, command.CompanyId, command.Request.ProjectId, ct))
            return ServiceResult<Guid>.Forbidden("Chỉ Admin công ty hoặc quản lý dự án liên quan mới có thể đề xuất phản ánh kỹ năng.");
        var skill = await _db.Skills.AnyAsync(item =>
            item.Id == command.Request.SkillId && item.IsApproved && item.Status == EntityStatus.Active, ct);
        if (!skill) return ServiceResult<Guid>.NotFound("Không tìm thấy kỹ năng đã được duyệt.");

        var profile = await _db.SkillProfiles.Include(item => item.Records)
            .ThenInclude(record => record.Endorsements)
            .SingleOrDefaultAsync(item => item.UserId == staff.LinkedUserId, ct);
        var existing = profile?.Records.SingleOrDefault(item => item.SkillId == command.Request.SkillId);
        if (type == SkillReflectionType.Add && existing is not null)
            return ServiceResult<Guid>.Failure("Kỹ năng đã tồn tại trong hồ sơ.");
        if (type is SkillReflectionType.Up or SkillReflectionType.Down && existing is null)
            return ServiceResult<Guid>.Failure("Không tìm thấy kỹ năng trong hồ sơ để phản ánh.");
        if (!SkillWorkflowRules.TryOptionalLevel(command.Request.ProposedLevel, out var proposedLevel))
            return ServiceResult<Guid>.Failure("Cấp độ kỹ năng đề xuất không hợp lệ.");

        var created = type switch
        {
            SkillReflectionType.Up when existing is not null && proposedLevel.HasValue =>
                CompanySkillReflectionRequest.CreateUp(
                    command.CompanyId, staff.LinkedUserId, staff.Id, command.Request.SkillId, actor.Id,
                    command.Request.ProjectId, command.Request.EvidenceDescription, existing.Level, proposedLevel.Value),
            SkillReflectionType.Down when existing is not null =>
                CompanySkillReflectionRequest.CreateDown(
                    command.CompanyId, staff.LinkedUserId, staff.Id, command.Request.SkillId, actor.Id,
                    command.Request.ProjectId, command.Request.EvidenceDescription, existing.Level,
                    command.Request.IncidentFrequency),
            SkillReflectionType.Add when proposedLevel.HasValue =>
                CompanySkillReflectionRequest.CreateAdd(
                    command.CompanyId, staff.LinkedUserId, staff.Id, command.Request.SkillId, actor.Id,
                    command.Request.ProjectId, command.Request.EvidenceDescription, proposedLevel.Value),
            _ => TaskMind.DomainLayer.TaskMind.Domain.Commons.Result.Result<CompanySkillReflectionRequest>
                .Failure("Cấp độ đề xuất là bắt buộc với loại Up/Add.")
        };
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<Guid>.Failure(created.Message);
        _db.CompanySkillReflectionRequests.Add(created.Data);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_CompanySkillReflectionRequests_CompanyId_StaffAccountId_SkillId"
            })
        {
            return ServiceResult<Guid>.Failure("Đã tồn tại yêu cầu phản ánh đang xử lý cho kỹ năng này.");
        }
        return ServiceResult<Guid>.Success(created.Data.Id, "Đã gửi đề xuất phản ánh kỹ năng.");
    }
}
