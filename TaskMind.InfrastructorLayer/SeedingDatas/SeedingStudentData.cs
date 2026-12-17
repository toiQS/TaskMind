using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingStudentData
    {
        public const string SheetName = "Students";

        public static List<Student> Read(IXLWorksheet sheet)
        {
            var result = new List<Student>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<Student>();
                var profile = SeedHelper.Create<TaskMind.DomainLayer.TaskMind.Domain.Entities.Profile>();
                SeedHelper.Set(item, "Profile", profile);
                var security = SeedHelper.Create<TaskMind.DomainLayer.TaskMind.Domain.Entities.Security>();
                SeedHelper.Set(item, "Security", security);
                SeedHelper.Set(item, "Id", Get("AccountId"));
                SeedHelper.Set(profile, "Id", Get("AccountId"));
                SeedHelper.Set(security, "Id", Get("AccountId"));
                SeedHelper.Set(item, "LinkedUserId", Get("LinkedUserId"));
                SeedHelper.Set(item, "SchoolId", Get("SchoolId"));
                SeedHelper.Set(item, "IsActive", Get("IsActive"));
                SeedHelper.Set(item, "CreatedAtUtc", Get("JoinedAtUtc"));
                SeedHelper.Set(item, "LeftAtUtc", Get("LeftAtUtc"));

                result.Add(item);
            }

            return result;
        }
    }
}
