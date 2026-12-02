using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Auths.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Result;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Auths;

internal static class PersonalAccountResolver
{
    public static async Task<Result<PersonalAccount>> ResolveAsync(
        IApplicationDbContext dbContext,
        ICurrentSessionProvider sessionProvider,
        CancellationToken cancellationToken)
    {
        var accountId = sessionProvider.GetUserId();
        if (!accountId.HasValue || accountId.Value == Guid.Empty)
            return Result<PersonalAccount>.Failure("Không xác định được tài khoản hiện tại.");

        var account = await dbContext.Accounts.SingleOrDefaultAsync(
            candidate => candidate.Id == accountId.Value,
            cancellationToken);
        if (account is null || !account.IsVerified || account.Status != EntityStatus.Active)
            return Result<PersonalAccount>.Failure("Tài khoản không đủ điều kiện truy cập dữ liệu cá nhân.");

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
                user => user.Id == userId &&
                        user.IsVerified &&
                        user.Status == EntityStatus.Active,
                cancellationToken))
            return Result<PersonalAccount>.Failure("Tài khoản không được liên kết với User đang hoạt động.");

        return Result<PersonalAccount>.Success(new PersonalAccount(account.Id, userId));
    }
}
