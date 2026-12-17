using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingSchoolProjectTeamData
    {
        public const string SheetName = "SchoolProjectTeams";

        public static List<SchoolProjectTeam> Read(IXLWorksheet sheet)
        {
            var result = new List<SchoolProjectTeam>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<SchoolProjectTeam>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "TopicId", Get("TopicId"));
                SeedHelper.Set(item, "LeaderStudentId", Get("LeaderStudentId"));
                SeedHelper.Set(item, "LeaderCode", Get("LeaderCode"));
                SeedHelper.Set(item, "LeaderName", Get("LeaderName"));
                SeedHelper.Set(item, "SubmittedAtUtc", Get("SubmittedAtUtc"));
                SeedHelper.Set(item, "Status", Get("Status"));
                SeedHelper.Set(item, "ReviewNote", Get("ReviewNote"));

                result.Add(item);
            }

            return result;
        }
    }
}
