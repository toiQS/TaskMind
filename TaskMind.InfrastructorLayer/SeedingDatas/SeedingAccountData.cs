using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingAccountData
    {
        public const string SheetName = "Accounts";

        public static List<Account> Read(IXLWorksheet sheet)
        {
            var result = new List<Account>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                Account item = Get("Discriminator") switch
                {
                    "Admin" => SeedHelper.Create<Admin>(),
                    "AdminCompany" => SeedHelper.Create<AdminCompany>(),
                    "AdminSchool" => SeedHelper.Create<AdminSchool>(),
                    "Staff" => SeedHelper.Create<Staff>(),
                    "Student" => SeedHelper.Create<Student>(),
                    "Teacher" => SeedHelper.Create<Teacher>(),
                    "User" => SeedHelper.Create<User>(),
                    var other => throw new System.InvalidOperationException($"Discriminator lạ: {other}")
                };
                var profile = SeedHelper.Create<TaskMind.DomainLayer.TaskMind.Domain.Entities.Profile>();
                SeedHelper.Set(item, "Profile", profile);
                var security = SeedHelper.Create<TaskMind.DomainLayer.TaskMind.Domain.Entities.Security>();
                SeedHelper.Set(item, "Security", security);
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(profile, "Id", Get("Id"));
                SeedHelper.Set(security, "Id", Get("Id"));
                // Cột "Discriminator": không có property tương ứng
                SeedHelper.Set(item, "Role", Get("Role"));
                SeedHelper.Set(profile, "Email", Get("Email"));
                SeedHelper.Set(profile, "CitizenId", Get("CitizenId (12 digits)"));
                // Cột "Password (plain, demo only)": không có property tương ứng
                SeedHelper.Set(security, "PasswordHash", Get("PasswordHash (BCrypt 12, shared)"));
                SeedHelper.Set(profile, "FirstName", Get("FirstName"));
                SeedHelper.Set(profile, "LastName", Get("LastName"));
                SeedHelper.Set(profile, "NickName", Get("NickName"));
                SeedHelper.Set(profile, "PhoneNumber", Get("PhoneNumber"));
                SeedHelper.Set(item, "IsVerified", Get("IsVerified"));
                SeedHelper.Set(item, "LinkedUserId", Get("LinkedUserId"));
                var organizationId = Get("CompanyId/SchoolId");
                if (item is AdminCompany or Staff)
                    SeedHelper.Set(item, "CompanyId", organizationId);
                else if (item is AdminSchool or Student or Teacher)
                    SeedHelper.Set(item, "SchoolId", organizationId);
                SeedHelper.Set(item, "IsActive", Get("IsActive"));
                SeedHelper.Set(item, "LeftAtUtc", Get("LeftAtUtc"));
                SeedHelper.Set(item, "Status", Get("Status"));
                SeedHelper.Set(item, "CreatedAtUtc", Get("CreatedAtUtc"));

                result.Add(item);
            }

            return result;
        }
    }
}
