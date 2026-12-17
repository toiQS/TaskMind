using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingReviewsData
    {
        public const string SheetName = "Reviews";

        public static IReadOnlyList<ReviewsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<ReviewsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new ReviewsSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    TargetType = GetString(row, firstColumn + 1),
                    TargetRefId = GetString(row, firstColumn + 2),
                    ReviewerAccountId = GetString(row, firstColumn + 3),
                    Rating15 = GetString(row, firstColumn + 4),
                    Comment = GetString(row, firstColumn + 5),
                    CreatedAtUtc = GetString(row, firstColumn + 6),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class ReviewsSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string TargetType { get; set; } = string.Empty;
        public string TargetRefId { get; set; } = string.Empty;
        public string ReviewerAccountId { get; set; } = string.Empty;
        public string Rating15 { get; set; } = string.Empty;
        public string Comment { get; set; } = string.Empty;
        public string CreatedAtUtc { get; set; } = string.Empty;
    }
}
