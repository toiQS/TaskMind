using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingSubmissionData
    {
        public const string SheetName = "Submissions";

        public static List<Submission> Read(IXLWorksheet sheet)
        {
            var result = new List<Submission>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<Submission>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "TestPaperId", Get("TestPaperId"));
                SeedHelper.Set(item, "UserId", Get("UserId"));
                SeedHelper.Set(item, "SubmittedAtUtc", Get("SubmittedAtUtc"));
                SeedHelper.Set(item, "Score", Get("Score (0-10, formula)"));
                // Cột "Result (pass >= 5)": không có property tương ứng

                result.Add(item);
            }

            return result;
        }
    }
}
