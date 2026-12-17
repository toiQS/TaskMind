using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingMessageData
    {
        public const string SheetName = "Messages";

        public static List<Message> Read(IXLWorksheet sheet)
        {
            var result = new List<Message>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<Message>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "ChatId", Get("ChatId"));
                SeedHelper.Set(item, "SenderAccountId", Get("SenderAccountId"));
                SeedHelper.Set(item, "Content", Get("Content"));
                SeedHelper.Set(item, "Status", Get("Status"));
                SeedHelper.Set(item, "SentAtUtc", Get("SentAtUtc"));

                result.Add(item);
            }

            return result;
        }
    }
}
