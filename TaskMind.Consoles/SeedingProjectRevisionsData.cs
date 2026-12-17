using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingProjectRevisionsData
    {
        public const string SheetName = "ProjectRevisions";

        public static IReadOnlyList<ProjectRevisionsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<ProjectRevisionsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new ProjectRevisionsSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    RepositoryId = GetString(row, firstColumn + 1),
                    ProjectId = GetString(row, firstColumn + 2),
                    ParentRevisionId = GetString(row, firstColumn + 3),
                    ManifestHash = GetString(row, firstColumn + 4),
                    Message = GetString(row, firstColumn + 5),
                    AuthorAccountId = GetString(row, firstColumn + 6),
                    IsRedacted = GetString(row, firstColumn + 7),
                    CreatedAtUtc = GetString(row, firstColumn + 8),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class ProjectRevisionsSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string RepositoryId { get; set; } = string.Empty;
        public string ProjectId { get; set; } = string.Empty;
        public string ParentRevisionId { get; set; } = string.Empty;
        public string ManifestHash { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string AuthorAccountId { get; set; } = string.Empty;
        public string IsRedacted { get; set; } = string.Empty;
        public string CreatedAtUtc { get; set; } = string.Empty;
    }
}
