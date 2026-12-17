using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingSummaryData
    {
        public const string SheetName = "Summary";

        public static IReadOnlyList<SummarySeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<SummarySeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new SummarySeedRow
                {
                    Sheet = GetString(row, firstColumn + 0),
                    RowsExclHeader = GetString(row, firstColumn + 1),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class SummarySeedRow
    {
        public string Sheet { get; set; } = string.Empty;
        public string RowsExclHeader { get; set; } = string.Empty;
    }
}
