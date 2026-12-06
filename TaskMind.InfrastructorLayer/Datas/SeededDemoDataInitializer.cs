using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.ObjectValues;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Result;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.Datas;

public static class SeededDemoDataInitializer
{
    private const int BCryptWorkFactor = 12;
    private const string CompanyEmail = "company@taskmind.test";
    private const string SchoolEmail = "school@taskmind.test";
    private const string CompanyTaxCode = "999900000001";

    public static async Task SeedAsync(
        ApplicationDbContext dbContext,
        string credentialsFilePath,
        CancellationToken cancellationToken = default)
    {
        var credentials = CreateCredentials();
        var demoEmails = credentials.Select(item => item.Email).ToArray();
        var existingDemoEmails = await FindExistingDemoEmailsAsync(
            dbContext, demoEmails, cancellationToken);

        var fullPath = Path.GetFullPath(credentialsFilePath);
        var pendingPath = fullPath + ".pending";
        if (existingDemoEmails.Count == demoEmails.Length)
        {
            if (!File.Exists(fullPath) && File.Exists(pendingPath))
                File.Move(pendingPath, fullPath);
            return;
        }

        if (existingDemoEmails.Count != 0)
            throw new InvalidOperationException(
                "Demo seed data is partially present. Remove the demo accounts before reseeding.");
        if (File.Exists(fullPath))
            throw new InvalidOperationException(
                $"Demo seed credentials already exist at '{fullPath}', but no demo accounts were found.");
        if (await dbContext.Companies.AnyAsync(
                company => company.Email == CompanyEmail || company.TaxCode == CompanyTaxCode,
                cancellationToken))
            throw new InvalidOperationException("Demo seed company email or tax code is already in use.");
        if (await dbContext.Schools.AnyAsync(
                school => school.Email == SchoolEmail,
                cancellationToken))
            throw new InvalidOperationException("Demo seed school email is already in use.");

        var credentialByEmail = credentials.ToDictionary(item => item.Email);
        var admin = Require(
            Admin.Create("900000000001", credentialByEmail["admin@taskmind.test"].Email,
                HashPassword(credentialByEmail["admin@taskmind.test"])),
            "admin");
        Verify(admin, "admin");

        var user = CreateUser(credentialByEmail["user@taskmind.test"], "900000000002");
        var companyOwner = CreateUser(credentialByEmail["company.owner@taskmind.test"], "900000000003");
        var schoolOwner = CreateUser(credentialByEmail["school.owner@taskmind.test"], "900000000004");
        var staffUser = CreateUser(credentialByEmail["staff.owner@taskmind.test"], "900000000005");
        var studentUser = CreateUser(credentialByEmail["student.owner@taskmind.test"], "900000000006");

        var company = Require(
            Company.Create(
                "TaskMind Demo Company",
                CompanyTaxCode,
                "Software",
                CompanyEmail,
                "+84900000001",
                companyOwner.Id,
                new Address("1 Demo Street", "Hanoi", "Vietnam")),
            "company");
        Ensure(company.Verify(), "company");

        var school = Require(
            School.Create(
                "TaskMind Demo School",
                "Software",
                SchoolEmail,
                "+84900000002",
                schoolOwner.Id,
                new Address("2 Demo Street", "Hanoi", "Vietnam")),
            "school");
        Ensure(school.Verify(), "school");

        var companyAdmin = Require(
            AdminCompany.CreateAdminCompany(
                "900000000007",
                credentialByEmail["admin.company@taskmind.test"].Email,
                HashPassword(credentialByEmail["admin.company@taskmind.test"]),
                company.Id,
                companyOwner.Id),
            "company admin");
        Verify(companyAdmin, "company admin");

        var schoolAdmin = Require(
            AdminSchool.CreateAdminSchool(
                "900000000008",
                credentialByEmail["admin.school@taskmind.test"].Email,
                HashPassword(credentialByEmail["admin.school@taskmind.test"]),
                school.Id,
                schoolOwner.Id),
            "school admin");
        Verify(schoolAdmin, "school admin");

        var staff = Require(
            Staff.Create(
                "900000000009",
                credentialByEmail["staff@taskmind.test"].Email,
                HashPassword(credentialByEmail["staff@taskmind.test"]),
                staffUser.Id,
                company.Id),
            "staff");
        Verify(staff, "staff");

        var student = Require(
            Student.Create(
                "900000000010",
                credentialByEmail["student@taskmind.test"].Email,
                HashPassword(credentialByEmail["student@taskmind.test"]),
                studentUser.Id,
                school.Id),
            "student");
        Verify(student, "student");

        var fullPathDirectory = Path.GetDirectoryName(fullPath)
            ?? throw new InvalidOperationException("Seed credential file path must have a parent directory.");
        Directory.CreateDirectory(fullPathDirectory);
        File.WriteAllText(pendingPath, FormatCredentials(credentials), new UTF8Encoding(false));

        await using (var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken))
        {
            dbContext.Admins.Add(admin);
            dbContext.Users.AddRange(user, companyOwner, schoolOwner, staffUser, studentUser);
            dbContext.Companies.Add(company);
            dbContext.Schools.Add(school);
            dbContext.AdminCompanies.Add(companyAdmin);
            dbContext.AdminSchools.Add(schoolAdmin);
            dbContext.Staffs.Add(staff);
            dbContext.Students.Add(student);

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        try
        {
            File.Move(pendingPath, fullPath);
        }
        catch (IOException exception)
        {
            throw new InvalidOperationException(
                $"Demo accounts were saved, but their credentials remain in the pending file '{pendingPath}'.",
                exception);
        }
    }

    private static async Task<HashSet<string>> FindExistingDemoEmailsAsync(
        ApplicationDbContext dbContext,
        string[] demoEmails,
        CancellationToken cancellationToken)
    {
        var existingEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        existingEmails.UnionWith(await dbContext.Users
            .Where(account => demoEmails.Contains(account.Profile.Email))
            .Select(account => account.Profile.Email)
            .ToListAsync(cancellationToken));
        existingEmails.UnionWith(await dbContext.Admins
            .Where(account => demoEmails.Contains(account.Profile.Email))
            .Select(account => account.Profile.Email)
            .ToListAsync(cancellationToken));
        existingEmails.UnionWith(await dbContext.AdminCompanies
            .Where(account => demoEmails.Contains(account.Profile.Email))
            .Select(account => account.Profile.Email)
            .ToListAsync(cancellationToken));
        existingEmails.UnionWith(await dbContext.AdminSchools
            .Where(account => demoEmails.Contains(account.Profile.Email))
            .Select(account => account.Profile.Email)
            .ToListAsync(cancellationToken));
        existingEmails.UnionWith(await dbContext.Staffs
            .Where(account => demoEmails.Contains(account.Profile.Email))
            .Select(account => account.Profile.Email)
            .ToListAsync(cancellationToken));
        existingEmails.UnionWith(await dbContext.Students
            .Where(account => demoEmails.Contains(account.Profile.Email))
            .Select(account => account.Profile.Email)
            .ToListAsync(cancellationToken));
        existingEmails.UnionWith(await dbContext.Teachers
            .Where(account => demoEmails.Contains(account.Profile.Email))
            .Select(account => account.Profile.Email)
            .ToListAsync(cancellationToken));
        return existingEmails;
    }

    private static IReadOnlyList<SeedCredential> CreateCredentials() =>
    [
        new("System admin", "admin@taskmind.test", GeneratePassword()),
        new("User", "user@taskmind.test", GeneratePassword()),
        new("Company owner user", "company.owner@taskmind.test", GeneratePassword()),
        new("Company admin", "admin.company@taskmind.test", GeneratePassword()),
        new("School owner user", "school.owner@taskmind.test", GeneratePassword()),
        new("School admin", "admin.school@taskmind.test", GeneratePassword()),
        new("Staff owner user", "staff.owner@taskmind.test", GeneratePassword()),
        new("Staff", "staff@taskmind.test", GeneratePassword()),
        new("Student owner user", "student.owner@taskmind.test", GeneratePassword()),
        new("Student", "student@taskmind.test", GeneratePassword())
    ];

    private static string GeneratePassword() =>
        RandomNumberGenerator.GetString(
            "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789-_",
            32);

    private static string HashPassword(SeedCredential credential) =>
        BCrypt.Net.BCrypt.HashPassword(credential.Password, workFactor: BCryptWorkFactor);

    private static User CreateUser(SeedCredential credential, string citizenId)
    {
        var user = Require(
            User.CreateUser(citizenId, credential.Email, HashPassword(credential)),
            credential.Role);
        Verify(user, credential.Role);
        return user;
    }

    private static void Verify(Account account, string role) =>
        Ensure(account.Verify(), role);

    private static void Ensure(Result result, string entityName)
    {
        if (!result.IsSuccess)
            throw new InvalidOperationException($"Could not verify demo {entityName}: {result.Message}");
    }

    private static T Require<T>(Result<T> result, string entityName)
        where T : class
    {
        if (!result.IsSuccess || result.Data is null)
            throw new InvalidOperationException($"Could not create demo {entityName}: {result.Message}");
        return result.Data;
    }

    private static string FormatCredentials(IEnumerable<SeedCredential> credentials)
    {
        var content = new StringBuilder()
            .AppendLine("TaskMind Development demo credentials")
            .AppendLine("Generated once during local Development database seeding.")
            .AppendLine("Keep this file private. Passwords are stored as BCrypt hashes in the database.")
            .AppendLine();
        foreach (var credential in credentials)
        {
            content.AppendLine($"[{credential.Role}]")
                .AppendLine($"Email: {credential.Email}")
                .AppendLine($"Password: {credential.Password}")
                .AppendLine();
        }
        return content.ToString();
    }

    private sealed record SeedCredential(string Role, string Email, string Password);
}
