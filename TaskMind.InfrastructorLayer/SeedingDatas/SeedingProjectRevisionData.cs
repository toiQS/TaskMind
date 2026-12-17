using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingProjectRevisionData
    {
        public const string SheetName = "ProjectRevisions";

        public static List<ProjectRevision> Read(IXLWorksheet sheet)
        {
            var result = new List<ProjectRevision>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<ProjectRevision>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "RepositoryId", Get("RepositoryId"));
                SeedHelper.Set(item, "ProjectId", Get("ProjectId"));
                SeedHelper.Set(item, "ParentRevisionId", Get("ParentRevisionId"));
                SeedHelper.Set(item, "ManifestHash", Get("ManifestHash"));
                SeedHelper.Set(item, "Message", Get("Message"));
                SeedHelper.Set(item, "AuthorAccountId", Get("AuthorAccountId"));
                SeedHelper.Set(item, "IsRedacted", Get("IsRedacted"));
                SeedHelper.Set(item, "CreatedAtUtc", Get("CreatedAtUtc"));

                result.Add(item);
            }

            return result;
        }
    }
}
