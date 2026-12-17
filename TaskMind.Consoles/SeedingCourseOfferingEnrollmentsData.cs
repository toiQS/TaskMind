using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingCourseOfferingEnrollmentsData
    {
        public const string SheetName = "CourseOfferingEnrollments";

        public static IReadOnlyList<CourseOfferingEnrollmentsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<CourseOfferingEnrollmentsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new CourseOfferingEnrollmentsSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    CourseOfferingId = GetString(row, firstColumn + 1),
                    StudentId = GetString(row, firstColumn + 2),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class CourseOfferingEnrollmentsSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string CourseOfferingId { get; set; } = string.Empty;
        public string StudentId { get; set; } = string.Empty;
    }
}
