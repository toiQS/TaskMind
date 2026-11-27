using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Text;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.Datas;

public static class SeededAdminInitializer
{
    public static async Task SeedAsync(ApplicationDbContext dbContext, AdminSeedOptions options)
    {
        var email = options.Email.Trim().ToLowerInvariant();
        if (!new EmailAddressAttribute().IsValid(email) ||
            !Profile.IsValidCitizenId(options.CitizenId) ||
            string.IsNullOrWhiteSpace(options.Password) ||
            options.Password.Length < 8 ||
            Encoding.UTF8.GetByteCount(options.Password) > 72)
            throw new InvalidOperationException(
                "AdminSeed requires a valid Email, a 12-digit CitizenId, and a password of 8 to 72 UTF-8 bytes.");

        var existingAdmin = await dbContext.Admins.AnyAsync(
            account => account.Profile.Email.ToUpper() == email.ToUpperInvariant());
        if (existingAdmin)
            return;

        var emailInUse = await AccountEmailQueries.ExistsAsync(dbContext, email);
        if (emailInUse)
            throw new InvalidOperationException("AdminSeed:Email is already used by another account.");

        var created = Admin.Create(
            options.CitizenId.Trim(),
            email,
            BCrypt.Net.BCrypt.HashPassword(options.Password, workFactor: 12));
        if (!created.IsSuccess || created.Data is null)
            throw new InvalidOperationException($"Could not create seeded admin account: {created.Message}");

        var verified = created.Data.Verify();
        if (!verified.IsSuccess)
            throw new InvalidOperationException($"Could not verify seeded admin account: {verified.Message}");

        dbContext.Admins.Add(created.Data);
        await dbContext.SaveChangesAsync();
    }
}
