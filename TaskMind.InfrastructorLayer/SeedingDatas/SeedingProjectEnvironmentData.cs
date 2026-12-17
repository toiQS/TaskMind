using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingProjectEnvironmentData
    {
        public const string SheetName = "ProjectEnvironments";

        public static List<ProjectEnvironment> Read(IXLWorksheet sheet)
        {
            var result = new List<ProjectEnvironment>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<ProjectEnvironment>();
                SeedHelper.Set(item, "Id", Get("Id"));
                // Cột "RepositoryId": không có property tương ứng
                SeedHelper.Set(item, "Environment", Get("Environment"));
                SeedHelper.Set(item, "CurrentRevisionId", Get("CurrentRevisionId"));

                result.Add(item);
            }

            return result;
        }
    }
}
