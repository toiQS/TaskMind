using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingCourseOfferingsData
    {
        public const string SheetName = "CourseOfferings";

        public static IReadOnlyList<CourseOfferingsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<CourseOfferingsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new CourseOfferingsSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    CourseId = GetString(row, firstColumn + 1),
                    SchoolId = GetString(row, firstColumn + 2),
                    TeacherId = GetString(row, firstColumn + 3),
                    ScheduleDaysFlags = GetString(row, firstColumn + 4),
                    StartTime = GetString(row, firstColumn + 5),
                    EndTime = GetString(row, firstColumn + 6),
                    Location = GetString(row, firstColumn + 7),
                    Capacity = GetString(row, firstColumn + 8),
                    IsRegistrationOpen = GetString(row, firstColumn + 9),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class CourseOfferingsSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string CourseId { get; set; } = string.Empty;
        public string SchoolId { get; set; } = string.Empty;
        public string TeacherId { get; set; } = string.Empty;
        public string ScheduleDaysFlags { get; set; } = string.Empty;
        public string StartTime { get; set; } = string.Empty;
        public string EndTime { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string Capacity { get; set; } = string.Empty;
        public string IsRegistrationOpen { get; set; } = string.Empty;
    }
}
