using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingAuditLogsData
    {
        public const string SheetName = "AuditLogs";

        public static IReadOnlyList<AuditLogsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<AuditLogsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new AuditLogsSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    ActorAccountId = GetString(row, firstColumn + 1),
                    Action = GetString(row, firstColumn + 2),
                    EntityType = GetString(row, firstColumn + 3),
                    EntityId = GetString(row, firstColumn + 4),
                    CreatedAtUtc = GetString(row, firstColumn + 5),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class AuditLogsSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string ActorAccountId { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string EntityType { get; set; } = string.Empty;
        public string EntityId { get; set; } = string.Empty;
        public string CreatedAtUtc { get; set; } = string.Empty;
    }
}
