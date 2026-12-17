using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingSubmissionsData
    {
        public const string SheetName = "Submissions";

        public static IReadOnlyList<SubmissionsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<SubmissionsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new SubmissionsSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    TestPaperId = GetString(row, firstColumn + 1),
                    UserId = GetString(row, firstColumn + 2),
                    SubmittedAtUtc = GetString(row, firstColumn + 3),
                    Score010Formula = GetString(row, firstColumn + 4),
                    ResultPass5 = GetString(row, firstColumn + 5),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class SubmissionsSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string TestPaperId { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string SubmittedAtUtc { get; set; } = string.Empty;
        public string Score010Formula { get; set; } = string.Empty;
        public string ResultPass5 { get; set; } = string.Empty;
    }
}
