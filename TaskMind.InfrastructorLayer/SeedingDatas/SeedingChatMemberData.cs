using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingChatMemberData
    {
        public const string SheetName = "ChatMembers";

        public static List<Chat.ChatMember> Read(IXLWorksheet sheet)
        {
            var result = new List<Chat.ChatMember>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<Chat.ChatMember>();
                // Cột "ChatId": không có property tương ứng
                SeedHelper.Set(item, "AccountId", Get("AccountId"));

                result.Add(item);
            }

            return result;
        }
    }
}
