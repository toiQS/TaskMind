using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingMessagesData
    {
        public const string SheetName = "Messages";

        public static IReadOnlyList<MessagesSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<MessagesSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new MessagesSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    ChatId = GetString(row, firstColumn + 1),
                    SenderAccountId = GetString(row, firstColumn + 2),
                    Content = GetString(row, firstColumn + 3),
                    Status = GetString(row, firstColumn + 4),
                    SentAtUtc = GetString(row, firstColumn + 5),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class MessagesSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string ChatId { get; set; } = string.Empty;
        public string SenderAccountId { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string SentAtUtc { get; set; } = string.Empty;
    }
}
