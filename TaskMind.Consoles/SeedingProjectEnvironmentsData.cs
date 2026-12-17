using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingProjectEnvironmentsData
    {
        public const string SheetName = "ProjectEnvironments";

        public static IReadOnlyList<ProjectEnvironmentsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<ProjectEnvironmentsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new ProjectEnvironmentsSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    RepositoryId = GetString(row, firstColumn + 1),
                    Environment = GetString(row, firstColumn + 2),
                    CurrentRevisionId = GetString(row, firstColumn + 3),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class ProjectEnvironmentsSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string RepositoryId { get; set; } = string.Empty;
        public string Environment { get; set; } = string.Empty;
        public string CurrentRevisionId { get; set; } = string.Empty;
    }
}
