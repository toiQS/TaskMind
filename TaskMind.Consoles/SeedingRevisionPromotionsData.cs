using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingRevisionPromotionsData
    {
        public const string SheetName = "RevisionPromotions";

        public static IReadOnlyList<RevisionPromotionsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<RevisionPromotionsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new RevisionPromotionsSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    RepositoryId = GetString(row, firstColumn + 1),
                    RevisionId = GetString(row, firstColumn + 2),
                    ResponsibleAccountId = GetString(row, firstColumn + 3),
                    Environment = GetString(row, firstColumn + 4),
                    PromotedAtUtc = GetString(row, firstColumn + 5),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class RevisionPromotionsSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string RepositoryId { get; set; } = string.Empty;
        public string RevisionId { get; set; } = string.Empty;
        public string ResponsibleAccountId { get; set; } = string.Empty;
        public string Environment { get; set; } = string.Empty;
        public string PromotedAtUtc { get; set; } = string.Empty;
    }
}
