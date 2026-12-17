using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingProjectMilestoneData
    {
        public const string SheetName = "ProjectMilestones";

        public static List<ProjectMilestone> Read(IXLWorksheet sheet)
        {
            var result = new List<ProjectMilestone>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<ProjectMilestone>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "ProjectId", Get("ProjectId"));
                SeedHelper.Set(item, "Title", Get("Title"));
                SeedHelper.Set(item, "DueAtUtc", Get("DueAtUtc"));

                result.Add(item);
            }

            return result;
        }
    }
}
