using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingREADMEData
    {
        public const string SheetName = "README";

        public static IReadOnlyList<READMESeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<READMESeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new READMESeedRow
                {
                    TaskMindDemoSeedingDataLarge = GetString(row, firstColumn + 0),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class READMESeedRow
    {
        public string TaskMindDemoSeedingDataLarge { get; set; } = string.Empty;
    }
}
