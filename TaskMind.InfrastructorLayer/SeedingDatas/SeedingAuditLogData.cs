using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingAuditLogData
    {
        public const string SheetName = "AuditLogs";

        public static List<AuditLog> Read(IXLWorksheet sheet)
        {
            var result = new List<AuditLog>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<AuditLog>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "ActorAccountId", Get("ActorAccountId"));
                SeedHelper.Set(item, "Action", Get("Action"));
                SeedHelper.Set(item, "EntityType", Get("EntityType"));
                SeedHelper.Set(item, "EntityId", Get("EntityId"));
                SeedHelper.Set(item, "CreatedAtUtc", Get("CreatedAtUtc"));

                result.Add(item);
            }

            return result;
        }
    }
}
