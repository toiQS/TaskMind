using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingSchoolProjectTopicsData
    {
        public const string SheetName = "SchoolProjectTopics";

        public static IReadOnlyList<SchoolProjectTopicsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<SchoolProjectTopicsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new SchoolProjectTopicsSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    SchoolId = GetString(row, firstColumn + 1),
                    CourseId = GetString(row, firstColumn + 2),
                    TeacherId = GetString(row, firstColumn + 3),
                    Title = GetString(row, firstColumn + 4),
                    Description = GetString(row, firstColumn + 5),
                    MaxTeamSize = GetString(row, firstColumn + 6),
                    DueDate = GetString(row, firstColumn + 7),
                    IsOpen = GetString(row, firstColumn + 8),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class SchoolProjectTopicsSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string SchoolId { get; set; } = string.Empty;
        public string CourseId { get; set; } = string.Empty;
        public string TeacherId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string MaxTeamSize { get; set; } = string.Empty;
        public string DueDate { get; set; } = string.Empty;
        public string IsOpen { get; set; } = string.Empty;
    }
}
