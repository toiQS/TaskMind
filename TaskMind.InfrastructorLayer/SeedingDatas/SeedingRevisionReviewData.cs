using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingRevisionReviewData
    {
        public const string SheetName = "RevisionReviews";

        public static List<RevisionReview> Read(IXLWorksheet sheet)
        {
            var result = new List<RevisionReview>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<RevisionReview>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "RevisionId", Get("RevisionId"));
                SeedHelper.Set(item, "ReviewerAccountId", Get("ReviewerAccountId"));
                SeedHelper.Set(item, "ReviewerRole", Get("ReviewerRole"));
                SeedHelper.Set(item, "Result", Get("Result"));
                SeedHelper.Set(item, "Comment", Get("Comment"));
                SeedHelper.Set(item, "ReviewedAtUtc", Get("ReviewedAtUtc"));

                result.Add(item);
            }

            return result;
        }
    }
}
