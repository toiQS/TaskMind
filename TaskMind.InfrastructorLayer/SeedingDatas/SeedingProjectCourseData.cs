using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingProjectCourseData
    {
        public const string SheetName = "ProjectCourses";

        public static List<ProjectCourse> Read(IXLWorksheet sheet)
        {
            var result = new List<ProjectCourse>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<ProjectCourse>();
                SeedHelper.Set(item, "ProjectId", Get("ProjectId"));
                SeedHelper.Set(item, "CourseId", Get("CourseId"));

                result.Add(item);
            }

            return result;
        }
    }
}
