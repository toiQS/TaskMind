using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingTestPaperData
    {
        public const string SheetName = "TestPapers";

        public static List<TestPaper> Read(IXLWorksheet sheet)
        {
            var result = new List<TestPaper>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<TestPaper>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "OwnerType", Get("OwnerType"));
                SeedHelper.Set(item, "OwnerId", Get("OwnerId"));
                SeedHelper.Set(item, "Title", Get("Title"));
                SeedHelper.Set(item, "DurationMinutes", Get("DurationMinutes"));

                result.Add(item);
            }

            return result;
        }
    }
}
