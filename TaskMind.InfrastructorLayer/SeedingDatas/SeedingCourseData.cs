using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingCourseData
    {
        public const string SheetName = "Courses";

        public static List<Course> Read(IXLWorksheet sheet)
        {
            var result = new List<Course>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<Course>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "Name", Get("Name"));
                SeedHelper.Set(item, "SchoolId", Get("SchoolId"));
                SeedHelper.Set(item, "TeacherId", Get("TeacherId (Teacher.AccountId)"));
                SeedHelper.Set(item, "Status", Get("Status"));

                result.Add(item);
            }

            return result;
        }
    }
}
