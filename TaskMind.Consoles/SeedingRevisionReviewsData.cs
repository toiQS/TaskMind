using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingRevisionReviewsData
    {
        public const string SheetName = "RevisionReviews";

        public static IReadOnlyList<RevisionReviewsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<RevisionReviewsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new RevisionReviewsSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    RevisionId = GetString(row, firstColumn + 1),
                    ReviewerAccountId = GetString(row, firstColumn + 2),
                    ReviewerRole = GetString(row, firstColumn + 3),
                    Result = GetString(row, firstColumn + 4),
                    Comment = GetString(row, firstColumn + 5),
                    ReviewedAtUtc = GetString(row, firstColumn + 6),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class RevisionReviewsSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string RevisionId { get; set; } = string.Empty;
        public string ReviewerAccountId { get; set; } = string.Empty;
        public string ReviewerRole { get; set; } = string.Empty;
        public string Result { get; set; } = string.Empty;
        public string Comment { get; set; } = string.Empty;
        public string ReviewedAtUtc { get; set; } = string.Empty;
    }
}
