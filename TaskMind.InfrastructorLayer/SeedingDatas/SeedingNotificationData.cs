using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingNotificationData
    {
        public const string SheetName = "Notifications";

        public static List<Notification> Read(IXLWorksheet sheet)
        {
            var result = new List<Notification>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<Notification>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "RecipientAccountId", Get("RecipientAccountId"));
                SeedHelper.Set(item, "Title", Get("Title"));
                SeedHelper.Set(item, "Message", Get("Message"));
                SeedHelper.Set(item, "Type", Get("Type"));
                SeedHelper.Set(item, "IsRead", Get("IsRead"));
                SeedHelper.Set(item, "CreatedAtUtc", Get("CreatedAtUtc"));

                result.Add(item);
            }

            return result;
        }
    }
}
