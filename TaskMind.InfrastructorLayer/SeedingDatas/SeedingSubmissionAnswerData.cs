using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingSubmissionAnswerData
    {
        public const string SheetName = "SubmissionAnswers";

        public static List<SubmissionAnswer> Read(IXLWorksheet sheet)
        {
            var result = new List<SubmissionAnswer>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<SubmissionAnswer>();
                SeedHelper.Set(item, "Id", Get("Id"));
                // Cột "SubmissionId": không có property tương ứng
                SeedHelper.Set(item, "QuestionId", Get("QuestionId"));
                SeedHelper.Set(item, "SelectedOptionIndex", Get("SelectedOptionIndex"));
                // Cột "Points": không có property tương ứng
                // Cột "EarnedPoints": không có property tương ứng

                result.Add(item);
            }

            return result;
        }
    }
}
