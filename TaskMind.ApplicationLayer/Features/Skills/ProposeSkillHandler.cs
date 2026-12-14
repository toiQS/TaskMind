using MediatR;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Handles the workflow to submit a skill proposal for review.</summary>
public sealed class ProposeSkillHandler :
    IRequestHandler<ProposeSkillCommand, ServiceResult<Guid>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ProposeSkillHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to submit a skill proposal for review.</summary>
    public async Task<ServiceResult<Guid>> Handle(ProposeSkillCommand command, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(command.Request.Name))
            return ServiceResult<Guid>.Failure("Tên kỹ năng không được để trống.");
        if (!SkillWorkflowRules.TryCategory(command.Request.Category, out var category))
            return ServiceResult<Guid>.Failure("Danh mục kỹ năng không hợp lệ.");
        var actor = await SkillWorkflowRules.GetActiveAccount(_db, _session, ct);
        var source = actor switch
        {
            AdminCompany adminCompany => await _db.Companies
                .Where(item => item.Id == adminCompany.CompanyId && item.IsVerified && item.Status == EntityStatus.Active)
                .Select(item => item.CompanyName).SingleOrDefaultAsync(ct),
            AdminSchool adminSchool => await _db.Schools
                .Where(item => item.Id == adminSchool.SchoolId && item.IsVerified && item.Status == EntityStatus.Active)
                .Select(item => item.SchoolName).SingleOrDefaultAsync(ct),
            _ => null
        };
        if (actor is null || source is null)
            return ServiceResult<Guid>.Forbidden("Chỉ quản trị viên công ty hoặc cơ sở đào tạo đang hoạt động mới có thể đề xuất kỹ năng.");
        if (await _db.Skills.AnyAsync(item => item.NormalizedName == command.Request.Name.Trim().ToUpperInvariant(), ct))
            return ServiceResult<Guid>.Failure("Kỹ năng đã tồn tại hoặc đang chờ duyệt.");

        var created = Skill.Propose(command.Request.Name, category, source);
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<Guid>.Failure(created.Message);
        _db.Skills.Add(created.Data);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_Skills_NormalizedName"
            })
        {
            return ServiceResult<Guid>.Failure("Kỹ năng đã tồn tại hoặc đang chờ duyệt.");
        }
        return ServiceResult<Guid>.Success(created.Data.Id, "Đã gửi đề xuất kỹ năng.");
    }
}
