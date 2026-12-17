using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingChatData
    {
        public const string SheetName = "Chats";

        public static List<Chat> Read(IXLWorksheet sheet)
        {
            var result = new List<Chat>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<Chat>();
                SeedHelper.Set(item, "Id", Get("Id"));
                // Cột "Label (demo)": không có property tương ứng
                // Cột "MemberCount": không có property tương ứng

                result.Add(item);
            }

            return result;
        }
    }
}
