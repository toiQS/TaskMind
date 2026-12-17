using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingProjectMemberData
    {
        public const string SheetName = "ProjectMembers";

        public static List<ProjectMember> Read(IXLWorksheet sheet)
        {
            var result = new List<ProjectMember>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<ProjectMember>();
                // Cột "ProjectId": không có property tương ứng
                SeedHelper.Set(item, "AccountId", Get("AccountId"));
                SeedHelper.Set(item, "Role", Get("Role"));
                SeedHelper.Set(item, "JoinedAt", Get("JoinedAt"));
                SeedHelper.Set(item, "LeftAt", Get("LeftAt"));

                result.Add(item);
            }

            return result;
        }
    }
}
