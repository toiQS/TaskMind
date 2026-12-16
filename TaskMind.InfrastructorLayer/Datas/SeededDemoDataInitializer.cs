using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using TaskMind.ApplicationLayer.Commons;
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
    private const string TeacherEmail = "teacher@taskmind.test";
    private static readonly string[] LegacyDemoEmails =
    [
        "admin@taskmind.test",
        "user@taskmind.test",
        "company.owner@taskmind.test",
        "admin.company@taskmind.test",
        "school.owner@taskmind.test",
        "admin.school@taskmind.test",
        "staff.owner@taskmind.test",
        "staff@taskmind.test",
        "student.owner@taskmind.test",
        "student@taskmind.test"
    ];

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
            if (await HasCanonicalLinkedDemoAccountsAsync(dbContext, cancellationToken))
            {
                if (!File.Exists(fullPath) && File.Exists(pendingPath))
                    File.Move(pendingPath, fullPath);
                await SeedTeacherDemoAsync(dbContext, fullPath + ".teacher", cancellationToken);
                return;
            }

            var legacyEmails = await FindExistingDemoEmailsAsync(
                dbContext, LegacyDemoEmails, cancellationToken);
            if (legacyEmails.Count == LegacyDemoEmails.Length)
                throw new InvalidOperationException(
                    "The existing Development demo accounts use separate credentials for linked roles. " +
                    "Back up and recreate the Development database to use the corrected shared-login seed.");
            throw new InvalidOperationException(
                "Development demo accounts are only partially seeded or have mismatched linked-role credentials. " +
                "Back up and recreate the Development database to use the corrected seed.");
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

        var user = CreateUser(
            credentialByEmail["user@taskmind.test"], "900000000002", "Demo", "User");
        var companyOwner = CreateUser(
            credentialByEmail["company.owner@taskmind.test"], "900000000003", "Demo", "Company Owner");
        var schoolOwner = CreateUser(
            credentialByEmail["school.owner@taskmind.test"], "900000000004", "Demo", "School Owner");
        var staffUser = CreateUser(
            credentialByEmail["staff@taskmind.test"], "900000000005", "Demo", "Staff");
        var studentUser = CreateUser(
            credentialByEmail["student@taskmind.test"], "900000000006", "Demo", "Student");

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
                credentialByEmail["company.owner@taskmind.test"].Email,
                companyOwner.Security.PasswordHash,
                company.Id,
                companyOwner.Id),
            "company admin");
        Verify(companyAdmin, "company admin");
        CopyUserProfile(companyOwner, companyAdmin);

        var schoolAdmin = Require(
            AdminSchool.CreateAdminSchool(
                "900000000008",
                credentialByEmail["school.owner@taskmind.test"].Email,
                schoolOwner.Security.PasswordHash,
                school.Id,
                schoolOwner.Id),
            "school admin");
        Verify(schoolAdmin, "school admin");
        CopyUserProfile(schoolOwner, schoolAdmin);

        var staff = Require(
            Staff.Create(
                "900000000009",
                credentialByEmail["staff@taskmind.test"].Email,
                staffUser.Security.PasswordHash,
                staffUser.Id,
                company.Id),
            "staff");
        Verify(staff, "staff");
        CopyUserProfile(staffUser, staff);

        var student = Require(
            Student.Create(
                "900000000010",
                credentialByEmail["student@taskmind.test"].Email,
                studentUser.Security.PasswordHash,
                studentUser.Id,
                school.Id),
            "student");
        Verify(student, "student");
        CopyUserProfile(studentUser, student);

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

        await SeedTeacherDemoAsync(dbContext, fullPath + ".teacher", cancellationToken);
    }

    private static async Task<bool> HasCanonicalLinkedDemoAccountsAsync(
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var companyOwner = await dbContext.Users.SingleOrDefaultAsync(
            item => item.Profile.Email == "company.owner@taskmind.test", cancellationToken);
        var schoolOwner = await dbContext.Users.SingleOrDefaultAsync(
            item => item.Profile.Email == "school.owner@taskmind.test", cancellationToken);
        var staffUser = await dbContext.Users.SingleOrDefaultAsync(
            item => item.Profile.Email == "staff@taskmind.test", cancellationToken);
        var studentUser = await dbContext.Users.SingleOrDefaultAsync(
            item => item.Profile.Email == "student@taskmind.test", cancellationToken);
        if (companyOwner is null || schoolOwner is null || staffUser is null || studentUser is null)
            return false;

        var companyAdmin = await dbContext.AdminCompanies.SingleOrDefaultAsync(
            item => item.LinkedUserId == companyOwner.Id, cancellationToken);
        var schoolAdmin = await dbContext.AdminSchools.SingleOrDefaultAsync(
            item => item.LinkedUserId == schoolOwner.Id, cancellationToken);
        var staff = await dbContext.Staffs.SingleOrDefaultAsync(
            item => item.LinkedUserId == staffUser.Id && item.IsActive, cancellationToken);
        var student = await dbContext.Students.SingleOrDefaultAsync(
            item => item.LinkedUserId == studentUser.Id && item.IsActive, cancellationToken);

        return HasMatchingLogin(companyOwner, companyAdmin) &&
               HasMatchingLogin(schoolOwner, schoolAdmin) &&
               HasMatchingLogin(staffUser, staff) &&
               HasMatchingLogin(studentUser, student);
    }

    private static bool HasMatchingLogin(User user, Account? member) =>
        member is not null &&
        string.Equals(user.Profile.Email, member.Profile.Email, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(user.Security.PasswordHash, member.Security.PasswordHash, StringComparison.Ordinal);

    private static async Task SeedTeacherDemoAsync(
        ApplicationDbContext dbContext,
        string credentialsFilePath,
        CancellationToken cancellationToken)
    {
        var fullPath = Path.GetFullPath(credentialsFilePath);
        var pendingPath = fullPath + ".pending";
        var existingTeacher = await dbContext.Teachers.SingleOrDefaultAsync(
            account => account.Profile.Email == TeacherEmail,
            cancellationToken);
        var existingTeacherUser = await dbContext.Users.SingleOrDefaultAsync(
            account => account.Profile.Email == TeacherEmail,
            cancellationToken);
        if (existingTeacher is not null || existingTeacherUser is not null)
        {
            if (existingTeacher is null || existingTeacherUser is null)
                throw new InvalidOperationException(
                    "The existing Development teacher seed does not follow the linked User login flow. " +
                    "Back up and recreate the Development database to use the corrected seed.");
            if (existingTeacher.LinkedUserId != existingTeacherUser.Id)
                throw new InvalidOperationException(
                    "The existing Development teacher seed does not follow the linked User login flow. " +
                    "Back up and recreate the Development database to use the corrected seed.");
            if (!File.Exists(fullPath) && File.Exists(pendingPath))
                File.Move(pendingPath, fullPath);
            return;
        }

        if (File.Exists(fullPath))
            throw new InvalidOperationException(
                $"Teacher seed credentials already exist at '{fullPath}', but no demo teacher was found.");
        if (await AccountEmailQueries.ExistsAsync(dbContext, TeacherEmail, cancellationToken))
            throw new InvalidOperationException("Demo teacher email is already in use.");

        var school = await dbContext.Schools.SingleOrDefaultAsync(
            item => item.Email == SchoolEmail,
            cancellationToken);
        var student = await dbContext.Students.SingleOrDefaultAsync(
            account => account.Profile.Email == "student@taskmind.test",
            cancellationToken);
        if (school is null || student is null)
            throw new InvalidOperationException(
                "The demo teacher requires the seeded school and student accounts.");

        var password = File.Exists(pendingPath)
            ? ReadTeacherSeedPassword(pendingPath)
            : GeneratePassword();
        var teacherUser = CreateUser(
            new SeedCredential("Teacher and User", TeacherEmail, password),
            "900000000012",
            "Demo",
            "Teacher");
        var teacher = Require(
            Teacher.Create(
                "900000000011",
                TeacherEmail,
                teacherUser.Security.PasswordHash,
                teacherUser.Id,
                school.Id),
            "teacher");
        Verify(teacher, "teacher");
        CopyUserProfile(teacherUser, teacher);

        var course = Require(Course.Create("TaskMind Demo Course", teacher, school), "course");
        Ensure(course.AddStudent(student), "course student");

        var directory = Path.GetDirectoryName(fullPath)
            ?? throw new InvalidOperationException("Teacher credential file path must have a parent directory.");
        Directory.CreateDirectory(directory);
        if (!File.Exists(pendingPath))
            File.WriteAllText(pendingPath, FormatTeacherCredentials(password), new UTF8Encoding(false));

        await using (var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken))
        {
            dbContext.Users.Add(teacherUser);
            dbContext.Teachers.Add(teacher);
            dbContext.Courses.Add(course);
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
                $"Demo teacher and course were saved, but the teacher credentials remain in '{pendingPath}'.",
                exception);
        }
    }

    private static string ReadTeacherSeedPassword(string path)
    {
        const string prefix = "Password: ";
        var passwordLine = File.ReadLines(path)
            .SingleOrDefault(line => line.StartsWith(prefix, StringComparison.Ordinal));
        if (passwordLine is null)
            throw new InvalidOperationException(
                $"Teacher seed credentials in '{path}' do not contain a password.");
        var password = passwordLine[prefix.Length..];
        if (password.Length < 8 || Encoding.UTF8.GetByteCount(password) > 72)
            throw new InvalidOperationException(
                $"Teacher seed credentials in '{path}' contain an invalid password.");
        return password;
    }

    private static string FormatTeacherCredentials(string password) =>
        new StringBuilder()
            .AppendLine("TaskMind Development teacher demo credentials")
            .AppendLine("[Teacher and User]")
            .AppendLine($"Email: {TeacherEmail}")
            .AppendLine($"Password: {password}")
            .ToString();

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
        new("Company owner (User + AdminCompany)", "company.owner@taskmind.test", GeneratePassword()),
        new("School owner (User + AdminSchool)", "school.owner@taskmind.test", GeneratePassword()),
        new("Staff member (User + Staff)", "staff@taskmind.test", GeneratePassword()),
        new("Student member (User + Student)", "student@taskmind.test", GeneratePassword())
    ];

    private static string GeneratePassword() =>
        RandomNumberGenerator.GetString(
            "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789-_",
            32);

    private static string HashPassword(SeedCredential credential) =>
        BCrypt.Net.BCrypt.HashPassword(credential.Password, workFactor: BCryptWorkFactor);

    private static User CreateUser(
        SeedCredential credential, string citizenId, string firstName, string lastName)
    {
        var user = Require(
            User.CreateUser(citizenId, credential.Email, HashPassword(credential)),
            credential.Role);
        Verify(user, credential.Role);
        var profileUpdated = user.Profile.UpdateProfile(
            firstName,
            lastName,
            $"{firstName} {lastName}",
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty);
        Ensure(profileUpdated, $"{credential.Role} profile");
        return user;
    }

    private static void CopyUserProfile(User user, Account member)
    {
        var profile = user.Profile;
        var updated = member.Profile.UpdateProfile(
            profile.FirstName,
            profile.LastName,
            profile.NickName,
            profile.Bio,
            profile.ImageUrl,
            profile.PhoneNumber,
            profile.Address.Street,
            profile.Address.City,
            profile.Address.Country);
        Ensure(updated, $"{member.Role} profile");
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
