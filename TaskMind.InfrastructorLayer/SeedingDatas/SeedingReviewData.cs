using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingReviewData
    {
        public const string SheetName = "Reviews";

        public static List<Review> Read(IXLWorksheet sheet)
        {
            var result = new List<Review>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<Review>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "TargetType", Get("TargetType"));
                SeedHelper.Set(item, "TargetRefId", Get("TargetRefId"));
                SeedHelper.Set(item, "ReviewerAccountId", Get("ReviewerAccountId"));
                SeedHelper.Set(item, "Rating", Get("Rating (1-5)"));
                SeedHelper.Set(item, "Comment", Get("Comment"));
                SeedHelper.Set(item, "CreatedAtUtc", Get("CreatedAtUtc"));

                result.Add(item);
            }

            return result;
        }
    }
}
