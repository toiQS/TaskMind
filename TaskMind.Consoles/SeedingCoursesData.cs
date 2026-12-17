using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingCoursesData
    {
        public const string SheetName = "Courses";

        public static IReadOnlyList<CoursesSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<CoursesSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new CoursesSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    Name = GetString(row, firstColumn + 1),
                    SchoolId = GetString(row, firstColumn + 2),
                    TeacherIdTeacherAccountId = GetString(row, firstColumn + 3),
                    Status = GetString(row, firstColumn + 4),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class CoursesSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string SchoolId { get; set; } = string.Empty;
        public string TeacherIdTeacherAccountId { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }
}
