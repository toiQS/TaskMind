using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingCourseStudentsData
    {
        public const string SheetName = "CourseStudents";

        public static IReadOnlyList<CourseStudentsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<CourseStudentsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new CourseStudentsSeedRow
                {
                    CourseId = GetString(row, firstColumn + 0),
                    StudentIdStudentAccountId = GetString(row, firstColumn + 1),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class CourseStudentsSeedRow
    {
        public string CourseId { get; set; } = string.Empty;
        public string StudentIdStudentAccountId { get; set; } = string.Empty;
    }
}
