using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingNotificationsData
    {
        public const string SheetName = "Notifications";

        public static IReadOnlyList<NotificationsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<NotificationsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new NotificationsSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    RecipientAccountId = GetString(row, firstColumn + 1),
                    Title = GetString(row, firstColumn + 2),
                    Message = GetString(row, firstColumn + 3),
                    Type = GetString(row, firstColumn + 4),
                    IsRead = GetString(row, firstColumn + 5),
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

    public sealed class NotificationsSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string RecipientAccountId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string IsRead { get; set; } = string.Empty;
        public string CreatedAtUtc { get; set; } = string.Empty;
    }
}
