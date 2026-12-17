using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingLocalProjectWorkspacesData
    {
        public const string SheetName = "LocalProjectWorkspaces";

        public static IReadOnlyList<LocalProjectWorkspacesSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<LocalProjectWorkspacesSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new LocalProjectWorkspacesSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    RepositoryId = GetString(row, firstColumn + 1),
                    AccountId = GetString(row, firstColumn + 2),
                    DeviceName = GetString(row, firstColumn + 3),
                    Environment = GetString(row, firstColumn + 4),
                    BaseRevisionId = GetString(row, firstColumn + 5),
                    WorkspaceStatus = GetString(row, firstColumn + 6),
                    LastSyncedAtUtc = GetString(row, firstColumn + 7),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class LocalProjectWorkspacesSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string RepositoryId { get; set; } = string.Empty;
        public string AccountId { get; set; } = string.Empty;
        public string DeviceName { get; set; } = string.Empty;
        public string Environment { get; set; } = string.Empty;
        public string BaseRevisionId { get; set; } = string.Empty;
        public string WorkspaceStatus { get; set; } = string.Empty;
        public string LastSyncedAtUtc { get; set; } = string.Empty;
    }
}
