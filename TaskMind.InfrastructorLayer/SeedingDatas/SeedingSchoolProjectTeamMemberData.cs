using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingSchoolProjectTeamMemberData
    {
        public const string SheetName = "SchoolProjectTeamMembers";

        public static List<SchoolProjectTeamMember> Read(IXLWorksheet sheet)
        {
            var result = new List<SchoolProjectTeamMember>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<SchoolProjectTeamMember>();
                SeedHelper.Set(item, "Id", Get("Id"));
                // Cột "TeamId": không có property tương ứng
                SeedHelper.Set(item, "StudentId", Get("StudentId"));
                SeedHelper.Set(item, "IsLeader", Get("IsLeader"));

                result.Add(item);
            }

            return result;
        }
    }
}
