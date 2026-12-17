using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingProjectRepositoryData
    {
        public const string SheetName = "ProjectRepositories";

        public static List<ProjectRepository> Read(IXLWorksheet sheet)
        {
            var result = new List<ProjectRepository>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<ProjectRepository>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "ProjectId", Get("ProjectId"));
                SeedHelper.Set(item, "StorageProvider", Get("StorageProvider"));
                SeedHelper.Set(item, "StorageRootRef", Get("StorageRootRef"));

                result.Add(item);
            }

            return result;
        }
    }
}
