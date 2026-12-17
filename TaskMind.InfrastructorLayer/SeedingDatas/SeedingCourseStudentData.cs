using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingCourseStudentData
    {
        public const string SheetName = "CourseStudents";

        public static List<CourseStudent> Read(IXLWorksheet sheet)
        {
            var result = new List<CourseStudent>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<CourseStudent>();
                // Cột "CourseId": không có property tương ứng
                SeedHelper.Set(item, "StudentId", Get("StudentId (Student.AccountId)"));

                result.Add(item);
            }

            return result;
        }
    }
}
