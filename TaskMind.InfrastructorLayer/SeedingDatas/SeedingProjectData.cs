using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingProjectData
    {
        public const string SheetName = "Projects";

        public static List<Project> Read(IXLWorksheet sheet)
        {
            var result = new List<Project>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<Project>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "Title", Get("Title"));
                SeedHelper.Set(item, "Description", Get("Description"));
                SeedHelper.Set(item, "SourceType", Get("SourceType"));
                SeedHelper.Set(item, "OwningEntityId", Get("OwningEntityId"));
                SeedHelper.Set(item, "IsExchangeProject", Get("IsExchangeProject"));
                SeedHelper.Set(item, "ProjectStatus", Get("ProjectStatus"));
                SeedHelper.Set(item, "CreatedAtUtc", Get("CreatedAtUtc"));

                result.Add(item);
            }

            return result;
        }
    }
}
