using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Auths;
using TaskMind.InfrastructorLayer.Datas;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.Testing;

[TestClass]
public sealed class SeededDemoDataInitializerTests
{
    [TestMethod]
    public async Task Seed_AddsTeacherAndAssignedCourseAndIsSafeToRerun()
    {
        var credentialsPath = Path.Combine(
            Path.GetTempPath(),
            "TaskMind.SeedTests",
            Guid.NewGuid().ToString("N"),
            ".taskmind-seed-credentials.txt");
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddLogging();
        serviceCollection.AddDataProtection();
        serviceCollection.AddMediatR(configuration =>
            configuration.RegisterServicesFromAssembly(typeof(LoginCommand).Assembly));
        serviceCollection.AddSingleton<ICurrentSessionProvider, EmptySessionProvider>();
        serviceCollection.AddDbContext<ApplicationDbContext>(options =>
            options.UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
                .ConfigureWarnings(warnings =>
                    warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
        await using var serviceProvider = serviceCollection.BuildServiceProvider();
        await using var scope = serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        try
        {
            await SeededDemoDataInitializer.SeedAsync(dbContext, credentialsPath);
            await SeededDemoDataInitializer.SeedAsync(dbContext, credentialsPath);

            var teacher = await dbContext.Teachers.SingleAsync(
                account => account.Profile.Email == "teacher@taskmind.test");
            var teacherUser = await dbContext.Users.SingleAsync(
                account => account.Profile.Email == "teacher@taskmind.test");
            var course = await dbContext.Courses.SingleAsync();
            var studentUser = await dbContext.Users.SingleAsync(
                account => account.Profile.Email == "student@taskmind.test");
            var studentId = await dbContext.Students
                .Where(account => account.LinkedUserId == studentUser.Id)
                .Select(account => account.Id)
                .SingleAsync();
            var companyOwner = await dbContext.Users.SingleAsync(
                account => account.Profile.Email == "company.owner@taskmind.test");
            var companyAdmin = await dbContext.AdminCompanies.SingleAsync(
                account => account.LinkedUserId == companyOwner.Id);
            var schoolOwner = await dbContext.Users.SingleAsync(
                account => account.Profile.Email == "school.owner@taskmind.test");
            var schoolAdmin = await dbContext.AdminSchools.SingleAsync(
                account => account.LinkedUserId == schoolOwner.Id);
            var staffUser = await dbContext.Users.SingleAsync(
                account => account.Profile.Email == "staff@taskmind.test");
            var staff = await dbContext.Staffs.SingleAsync(
                account => account.LinkedUserId == staffUser.Id);
            var student = await dbContext.Students.SingleAsync(
                account => account.LinkedUserId == studentUser.Id);

            Assert.IsTrue(teacher.IsVerified);
            Assert.AreEqual(teacherUser.Id, teacher.LinkedUserId);
            Assert.AreEqual(teacherUser.Security.PasswordHash, teacher.Security.PasswordHash);
            Assert.AreEqual(companyOwner.Profile.Email, companyAdmin.Profile.Email);
            Assert.AreEqual(companyOwner.Security.PasswordHash, companyAdmin.Security.PasswordHash);
            Assert.AreEqual(schoolOwner.Security.PasswordHash, schoolAdmin.Security.PasswordHash);
            Assert.AreEqual(staffUser.Security.PasswordHash, staff.Security.PasswordHash);
            Assert.AreEqual(studentUser.Security.PasswordHash, student.Security.PasswordHash);
            Assert.AreEqual("Demo", companyOwner.Profile.FirstName);
            Assert.AreEqual("Demo Company Owner", companyOwner.Profile.NickName);
            Assert.AreEqual(teacher.Id, course.TeacherId);
            Assert.IsTrue(course.StudentIds.Contains(studentId));
            Assert.AreEqual(student.Id, studentId);
            Assert.IsTrue(File.Exists(credentialsPath + ".teacher"));

            var loginHandler = new LoginHandler(
                dbContext,
                new SeedAuthenticationTokenService(),
                new SeedLoginSelectionTokenService());
            var linkedLoginCases = new[]
            {
                ("company.owner@taskmind.test", credentialsPath, "Company owner (User + AdminCompany)",
                    AccountRole.AdminCompany),
                ("school.owner@taskmind.test", credentialsPath, "School owner (User + AdminSchool)",
                    AccountRole.AdminSchool),
                ("staff@taskmind.test", credentialsPath, "Staff member (User + Staff)", AccountRole.Staff),
                ("student@taskmind.test", credentialsPath, "Student member (User + Student)", AccountRole.Student),
                ("teacher@taskmind.test", credentialsPath + ".teacher", "Teacher and User", AccountRole.Teacher)
            };
            foreach (var (email, path, credentialRole, expectedRole) in linkedLoginCases)
            {
                var login = await loginHandler.Handle(
                    new LoginCommand(email, ReadSeedPassword(path, credentialRole)),
                    CancellationToken.None);

                Assert.IsTrue(login.IsSuccess, $"Login failed for {email}: {login.Message}");
                Assert.IsTrue(login.Data!.RequiresRoleSelection, $"Role selection missing for {email}.");
                Assert.IsTrue(login.Data.AvailableRoles.Contains(AccountRole.User.ToString()));
                Assert.IsTrue(login.Data.AvailableRoles.Contains(expectedRole.ToString()));
            }
        }
        finally
        {
            var directory = Path.GetDirectoryName(credentialsPath)!;
            foreach (var filePath in new[]
                     {
                         credentialsPath,
                         credentialsPath + ".pending",
                         credentialsPath + ".teacher",
                         credentialsPath + ".teacher.pending"
                     })
            {
                if (File.Exists(filePath))
                    File.Delete(filePath);
            }
            if (Directory.Exists(directory))
                Directory.Delete(directory);
        }
    }

    private static string ReadSeedPassword(string path, string role)
    {
        var lines = File.ReadAllLines(path);
        var roleIndex = Array.IndexOf(lines, $"[{role}]");
        if (roleIndex < 0)
            throw new InvalidOperationException($"Credential role '{role}' was not found in '{path}'.");
        var passwordLine = lines.Skip(roleIndex + 1)
            .FirstOrDefault(line => line.StartsWith("Password: ", StringComparison.Ordinal));
        Assert.IsNotNull(passwordLine);
        return passwordLine["Password: ".Length..];
    }

    private sealed class EmptySessionProvider : ICurrentSessionProvider
    {
        public Guid? GetUserId() => null;
    }

    private sealed class SeedAuthenticationTokenService : IAuthenticationTokenService
    {
        public AuthenticationTokenPair CreateTokenPair(Guid accountId, string email, AccountRole role) =>
            new("access", DateTimeOffset.UtcNow.AddMinutes(15), "refresh", DateTimeOffset.UtcNow.AddDays(1));

        public string CreateOpaqueToken() => "opaque";
        public string HashToken(string token) => $"hash:{token}";
    }

    private sealed class SeedLoginSelectionTokenService : ILoginSelectionTokenService
    {
        public string Create(Guid userId, IReadOnlyCollection<AccountRole> roles) => "selection";

        public bool TryValidate(string token, out LoginSelection selection)
        {
            selection = new LoginSelection(Guid.Empty, []);
            return false;
        }
    }
}
