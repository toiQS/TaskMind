using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingStaffData
    {
        public const string SheetName = "Staffs";

        public static List<Staff> Read(IXLWorksheet sheet)
        {
            var result = new List<Staff>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<Staff>();
                var profile = SeedHelper.Create<TaskMind.DomainLayer.TaskMind.Domain.Entities.Profile>();
                SeedHelper.Set(item, "Profile", profile);
                var security = SeedHelper.Create<TaskMind.DomainLayer.TaskMind.Domain.Entities.Security>();
                SeedHelper.Set(item, "Security", security);
                SeedHelper.Set(item, "Id", Get("AccountId"));
                SeedHelper.Set(profile, "Id", Get("AccountId"));
                SeedHelper.Set(security, "Id", Get("AccountId"));
                SeedHelper.Set(item, "LinkedUserId", Get("LinkedUserId"));
                SeedHelper.Set(item, "CompanyId", Get("CompanyId"));
                SeedHelper.Set(item, "IsActive", Get("IsActive"));
                SeedHelper.Set(item, "CanManageRecruitment", Get("CanManageRecruitment"));
                SeedHelper.Set(item, "CreatedAtUtc", Get("JoinedAtUtc"));
                SeedHelper.Set(item, "LeftAtUtc", Get("LeftAtUtc"));

                result.Add(item);
            }

            return result;
        }
    }
}
