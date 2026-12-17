using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingChatsData
    {
        public const string SheetName = "Chats";

        public static IReadOnlyList<ChatsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<ChatsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new ChatsSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    LabelDemo = GetString(row, firstColumn + 1),
                    MemberCount = GetString(row, firstColumn + 2),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class ChatsSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string LabelDemo { get; set; } = string.Empty;
        public string MemberCount { get; set; } = string.Empty;
    }
}
