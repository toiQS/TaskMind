using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingRevisionPromotionData
    {
        public const string SheetName = "RevisionPromotions";

        public static List<RevisionPromotion> Read(IXLWorksheet sheet)
        {
            var result = new List<RevisionPromotion>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<RevisionPromotion>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "RepositoryId", Get("RepositoryId"));
                SeedHelper.Set(item, "RevisionId", Get("RevisionId"));
                SeedHelper.Set(item, "ResponsibleAccountId", Get("ResponsibleAccountId"));
                SeedHelper.Set(item, "Environment", Get("Environment"));
                SeedHelper.Set(item, "PromotedAtUtc", Get("PromotedAtUtc"));

                result.Add(item);
            }

            return result;
        }
    }
}
