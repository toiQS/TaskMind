using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingCourseOfferingData
    {
        public const string SheetName = "CourseOfferings";

        public static List<CourseOffering> Read(IXLWorksheet sheet)
        {
            var result = new List<CourseOffering>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<CourseOffering>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "CourseId", Get("CourseId"));
                SeedHelper.Set(item, "SchoolId", Get("SchoolId"));
                SeedHelper.Set(item, "TeacherId", Get("TeacherId"));
                SeedHelper.Set(item, "ScheduleDays", Get("ScheduleDays (flags)"));
                SeedHelper.Set(item, "StartTime", Get("StartTime"));
                SeedHelper.Set(item, "EndTime", Get("EndTime"));
                SeedHelper.Set(item, "Location", Get("Location"));
                SeedHelper.Set(item, "Capacity", Get("Capacity"));
                SeedHelper.Set(item, "IsRegistrationOpen", Get("IsRegistrationOpen"));

                result.Add(item);
            }

            return result;
        }
    }
}
