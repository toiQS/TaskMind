using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingRevisionFileEntriesData
    {
        public const string SheetName = "RevisionFileEntries";

        public static IReadOnlyList<RevisionFileEntriesSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<RevisionFileEntriesSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new RevisionFileEntriesSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    RevisionId = GetString(row, firstColumn + 1),
                    Path = GetString(row, firstColumn + 2),
                    StorageObjectRef = GetString(row, firstColumn + 3),
                    ContentHashSHA256 = GetString(row, firstColumn + 4),
                    SizeBytes = GetString(row, firstColumn + 5),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class RevisionFileEntriesSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string RevisionId { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
        public string StorageObjectRef { get; set; } = string.Empty;
        public string ContentHashSHA256 { get; set; } = string.Empty;
        public string SizeBytes { get; set; } = string.Empty;
    }
}
