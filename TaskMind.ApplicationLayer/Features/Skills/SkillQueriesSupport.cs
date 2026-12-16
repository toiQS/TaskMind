using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Skills;

internal sealed record ResolvedSkillAccount(Guid AccountId, Guid UserId);

internal static class SkillAccountResolver
{
    public static async Task<TaskMind.DomainLayer.TaskMind.Domain.Commons.Result.Result<ResolvedSkillAccount>> ResolveAsync(
        IApplicationDbContext dbContext,
        ICurrentSessionProvider sessionProvider,
        CancellationToken cancellationToken)
    {
        var accountId = sessionProvider.GetUserId();
        if (!accountId.HasValue || accountId.Value == Guid.Empty)
            return TaskMind.DomainLayer.TaskMind.Domain.Commons.Result.Result<ResolvedSkillAccount>.Failure(
                "Không xác định được tài khoản hiện tại.");

        var account = await dbContext.Accounts.SingleOrDefaultAsync(
            candidate => candidate.Id == accountId.Value,
            cancellationToken);
        if (account is null || !account.IsVerified || account.Status != EntityStatus.Active)
            return TaskMind.DomainLayer.TaskMind.Domain.Commons.Result.Result<ResolvedSkillAccount>.Failure(
                "Tài khoản không đủ điều kiện truy cập hồ sơ kỹ năng.");

        var userId = account switch
        {
            User user => user.Id,
            Staff staff when staff.IsActive => staff.LinkedUserId,
            Student student when student.IsActive => student.LinkedUserId,
            Teacher teacher when teacher.IsActive => teacher.LinkedUserId,
            AdminCompany adminCompany => adminCompany.LinkedUserId,
            AdminSchool adminSchool => adminSchool.LinkedUserId,
            _ => Guid.Empty
        };
        if (userId == Guid.Empty ||
            !await dbContext.Users.AnyAsync(
                user => user.Id == userId && user.IsVerified && user.Status == EntityStatus.Active,
                cancellationToken))
            return TaskMind.DomainLayer.TaskMind.Domain.Commons.Result.Result<ResolvedSkillAccount>.Failure(
                "Tài khoản hiện tại không được liên kết với hồ sơ User đang hoạt động.");

        return TaskMind.DomainLayer.TaskMind.Domain.Commons.Result.Result<ResolvedSkillAccount>.Success(
            new ResolvedSkillAccount(account.Id, userId));
    }
}
