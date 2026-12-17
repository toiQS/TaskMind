using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingProjectRepositoriesData
    {
        public const string SheetName = "ProjectRepositories";

        public static IReadOnlyList<ProjectRepositoriesSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<ProjectRepositoriesSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new ProjectRepositoriesSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    ProjectId = GetString(row, firstColumn + 1),
                    StorageProvider = GetString(row, firstColumn + 2),
                    StorageRootRef = GetString(row, firstColumn + 3),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class ProjectRepositoriesSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string ProjectId { get; set; } = string.Empty;
        public string StorageProvider { get; set; } = string.Empty;
        public string StorageRootRef { get; set; } = string.Empty;
    }
}
