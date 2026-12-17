using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingProjectProgressData
    {
        public const string SheetName = "ProjectProgress";

        public static IReadOnlyList<ProjectProgressSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<ProjectProgressSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new ProjectProgressSeedRow
                {
                    ProjectId = GetString(row, firstColumn + 0),
                    Title = GetString(row, firstColumn + 1),
                    ProjectStatus = GetString(row, firstColumn + 2),
                    TotalWeight = GetString(row, firstColumn + 3),
                    CompletedWeight = GetString(row, firstColumn + 4),
                    Progress = GetString(row, firstColumn + 5),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class ProjectProgressSeedRow
    {
        public string ProjectId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string ProjectStatus { get; set; } = string.Empty;
        public string TotalWeight { get; set; } = string.Empty;
        public string CompletedWeight { get; set; } = string.Empty;
        public string Progress { get; set; } = string.Empty;
    }
}
