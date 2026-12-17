using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingTestPapersData
    {
        public const string SheetName = "TestPapers";

        public static IReadOnlyList<TestPapersSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<TestPapersSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new TestPapersSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    OwnerType = GetString(row, firstColumn + 1),
                    OwnerId = GetString(row, firstColumn + 2),
                    Title = GetString(row, firstColumn + 3),
                    DurationMinutes = GetString(row, firstColumn + 4),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class TestPapersSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string OwnerType { get; set; } = string.Empty;
        public string OwnerId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string DurationMinutes { get; set; } = string.Empty;
    }
}
