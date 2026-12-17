using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingProjectMilestonesData
    {
        public const string SheetName = "ProjectMilestones";

        public static IReadOnlyList<ProjectMilestonesSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<ProjectMilestonesSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new ProjectMilestonesSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    ProjectId = GetString(row, firstColumn + 1),
                    Title = GetString(row, firstColumn + 2),
                    DueAtUtc = GetString(row, firstColumn + 3),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class ProjectMilestonesSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string ProjectId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string DueAtUtc { get; set; } = string.Empty;
    }
}
