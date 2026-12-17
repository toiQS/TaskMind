using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingRevisionFileEntryData
    {
        public const string SheetName = "RevisionFileEntries";

        public static List<RevisionFileEntry> Read(IXLWorksheet sheet)
        {
            var result = new List<RevisionFileEntry>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<RevisionFileEntry>();
                SeedHelper.Set(item, "Id", Get("Id"));
                // Cột "RevisionId": không có property tương ứng
                SeedHelper.Set(item, "Path", Get("Path"));
                SeedHelper.Set(item, "StorageObjectRef", Get("StorageObjectRef"));
                SeedHelper.Set(item, "ContentHash", Get("ContentHash (SHA-256)"));
                SeedHelper.Set(item, "Size", Get("Size (bytes)"));

                result.Add(item);
            }

            return result;
        }
    }
}
