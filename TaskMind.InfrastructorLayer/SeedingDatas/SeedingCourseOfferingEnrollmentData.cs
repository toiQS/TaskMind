using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingCourseOfferingEnrollmentData
    {
        public const string SheetName = "CourseOfferingEnrollments";

        public static List<CourseOfferingEnrollment> Read(IXLWorksheet sheet)
        {
            var result = new List<CourseOfferingEnrollment>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<CourseOfferingEnrollment>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "CourseOfferingId", Get("CourseOfferingId"));
                SeedHelper.Set(item, "StudentId", Get("StudentId"));

                result.Add(item);
            }

            return result;
        }
    }
}
