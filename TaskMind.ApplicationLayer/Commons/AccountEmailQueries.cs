using Microsoft.EntityFrameworkCore;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Commons;

/// <summary>Các truy vấn dùng chung để tìm tài khoản theo email trên những loại tài khoản được hỗ trợ.</summary>
public static class AccountEmailQueries
{
    /// <summary>Tìm tất cả tài khoản có email khớp sau khi chuẩn hóa khoảng trắng và chữ hoa/thường.</summary>
    public static async Task<List<Account>> FindByEmailAsync(
        IApplicationDbContext dbContext,
        string email,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.Trim().ToUpperInvariant();
        var accounts = new List<Account>();
        accounts.AddRange(await dbContext.Users
            .Where(account => account.Profile.Email.ToUpper() == normalizedEmail)
            .ToListAsync(cancellationToken));
        accounts.AddRange(await dbContext.Admins
            .Where(account => account.Profile.Email.ToUpper() == normalizedEmail)
            .ToListAsync(cancellationToken));
        accounts.AddRange(await dbContext.AdminCompanies
            .Where(account => account.Profile.Email.ToUpper() == normalizedEmail)
            .ToListAsync(cancellationToken));
        accounts.AddRange(await dbContext.AdminSchools
            .Where(account => account.Profile.Email.ToUpper() == normalizedEmail)
            .ToListAsync(cancellationToken));
        accounts.AddRange(await dbContext.Staffs
            .Where(account => account.Profile.Email.ToUpper() == normalizedEmail)
            .ToListAsync(cancellationToken));
        accounts.AddRange(await dbContext.Teachers
            .Where(account => account.Profile.Email.ToUpper() == normalizedEmail)
            .ToListAsync(cancellationToken));
        accounts.AddRange(await dbContext.Students
            .Where(account => account.Profile.Email.ToUpper() == normalizedEmail)
            .ToListAsync(cancellationToken));

        return accounts;
    }

    /// <summary>Kiểm tra email đã được sử dụng bởi bất kỳ loại tài khoản nào hay chưa.</summary>
    public static async Task<bool> ExistsAsync(
        IApplicationDbContext dbContext,
        string email,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.Trim().ToUpperInvariant();
        return await dbContext.Users.AnyAsync(
                   account => account.Profile.Email.ToUpper() == normalizedEmail, cancellationToken) ||
               await dbContext.Admins.AnyAsync(
                   account => account.Profile.Email.ToUpper() == normalizedEmail, cancellationToken) ||
               await dbContext.AdminCompanies.AnyAsync(
                   account => account.Profile.Email.ToUpper() == normalizedEmail, cancellationToken) ||
               await dbContext.AdminSchools.AnyAsync(
                   account => account.Profile.Email.ToUpper() == normalizedEmail, cancellationToken) ||
               await dbContext.Staffs.AnyAsync(
                   account => account.Profile.Email.ToUpper() == normalizedEmail, cancellationToken) ||
               await dbContext.Teachers.AnyAsync(
                   account => account.Profile.Email.ToUpper() == normalizedEmail, cancellationToken) ||
               await dbContext.Students.AnyAsync(
                   account => account.Profile.Email.ToUpper() == normalizedEmail, cancellationToken);
    }
}
