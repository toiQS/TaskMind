using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingProjectsData
    {
        public const string SheetName = "Projects";

        public static IReadOnlyList<ProjectsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<ProjectsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new ProjectsSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    Title = GetString(row, firstColumn + 1),
                    Description = GetString(row, firstColumn + 2),
                    SourceType = GetString(row, firstColumn + 3),
                    OwningEntityId = GetString(row, firstColumn + 4),
                    IsExchangeProject = GetString(row, firstColumn + 5),
                    ProjectStatus = GetString(row, firstColumn + 6),
                    CreatedAtUtc = GetString(row, firstColumn + 7),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class ProjectsSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string SourceType { get; set; } = string.Empty;
        public string OwningEntityId { get; set; } = string.Empty;
        public string IsExchangeProject { get; set; } = string.Empty;
        public string ProjectStatus { get; set; } = string.Empty;
        public string CreatedAtUtc { get; set; } = string.Empty;
    }
}
