using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Assessments;

internal static class AssessmentAccountResolver
{
    /// <summary>Resolves the active account and its linked user, if available.</summary>
    public static async Task<TaskMind.DomainLayer.TaskMind.Domain.Commons.Result.Result<AssessmentAccount>> ResolveAsync(
        IApplicationDbContext dbContext,
        ICurrentSessionProvider sessionProvider,
        CancellationToken cancellationToken)
    {
        var accountId = sessionProvider.GetUserId();
        if (!accountId.HasValue || accountId.Value == Guid.Empty)
            return TaskMind.DomainLayer.TaskMind.Domain.Commons.Result.Result<AssessmentAccount>.Failure(
                "Không xác định được tài khoản hiện tại.");

        var account = await dbContext.Accounts.SingleOrDefaultAsync(
            item => item.Id == accountId.Value,
            cancellationToken);
        if (account is null || !account.IsVerified || account.Status != EntityStatus.Active)
            return TaskMind.DomainLayer.TaskMind.Domain.Commons.Result.Result<AssessmentAccount>.Failure(
                "Tài khoản không đủ điều kiện thực hiện thao tác này.");

        var userId = account switch
        {
            User user => user.Id,
            Staff staff when staff.IsActive => staff.LinkedUserId,
            Student student when student.IsActive => student.LinkedUserId,
            Teacher teacher when teacher.IsActive => teacher.LinkedUserId,
            AdminCompany adminCompany => adminCompany.LinkedUserId,
            AdminSchool adminSchool => adminSchool.LinkedUserId,
            _ => (Guid?)null
        };
        if (userId.HasValue &&
            !await dbContext.Users.AnyAsync(
                user => user.Id == userId.Value &&
                        user.IsVerified &&
                        user.Status == EntityStatus.Active,
                cancellationToken))
            userId = null;

        return TaskMind.DomainLayer.TaskMind.Domain.Commons.Result.Result<AssessmentAccount>.Success(
            new AssessmentAccount(account.Id, userId, account));
    }
}
