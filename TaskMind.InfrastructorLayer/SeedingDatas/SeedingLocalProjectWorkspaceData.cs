using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingLocalProjectWorkspaceData
    {
        public const string SheetName = "LocalProjectWorkspaces";

        public static List<LocalProjectWorkspace> Read(IXLWorksheet sheet)
        {
            var result = new List<LocalProjectWorkspace>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<LocalProjectWorkspace>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "RepositoryId", Get("RepositoryId"));
                SeedHelper.Set(item, "AccountId", Get("AccountId"));
                SeedHelper.Set(item, "DeviceName", Get("DeviceName"));
                SeedHelper.Set(item, "Environment", Get("Environment"));
                SeedHelper.Set(item, "BaseRevisionId", Get("BaseRevisionId"));
                SeedHelper.Set(item, "WorkspaceStatus", Get("WorkspaceStatus"));
                SeedHelper.Set(item, "LastSyncedAtUtc", Get("LastSyncedAtUtc"));

                result.Add(item);
            }

            return result;
        }
    }
}
