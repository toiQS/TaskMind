using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingChatMembersData
    {
        public const string SheetName = "ChatMembers";

        public static IReadOnlyList<ChatMembersSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<ChatMembersSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new ChatMembersSeedRow
                {
                    ChatId = GetString(row, firstColumn + 0),
                    AccountId = GetString(row, firstColumn + 1),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class ChatMembersSeedRow
    {
        public string ChatId { get; set; } = string.Empty;
        public string AccountId { get; set; } = string.Empty;
    }
}
