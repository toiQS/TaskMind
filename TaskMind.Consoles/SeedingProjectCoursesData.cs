using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingProjectCoursesData
    {
        public const string SheetName = "ProjectCourses";

        public static IReadOnlyList<ProjectCoursesSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<ProjectCoursesSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new ProjectCoursesSeedRow
                {
                    ProjectId = GetString(row, firstColumn + 0),
                    CourseId = GetString(row, firstColumn + 1),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class ProjectCoursesSeedRow
    {
        public string ProjectId { get; set; } = string.Empty;
        public string CourseId { get; set; } = string.Empty;
    }
}
