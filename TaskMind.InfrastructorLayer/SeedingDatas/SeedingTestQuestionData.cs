using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingTestQuestionData
    {
        public const string SheetName = "TestQuestions";

        public static List<TestQuestion> Read(IXLWorksheet sheet)
        {
            var result = new List<TestQuestion>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<TestQuestion>();
                SeedHelper.Set(item, "Id", Get("Id"));
                // Cột "TestPaperId": không có property tương ứng
                SeedHelper.Set(item, "Prompt", Get("Prompt"));
                SeedHelper.Set(item, "Option0", Get("Option0"));
                SeedHelper.Set(item, "Option1", Get("Option1"));
                SeedHelper.Set(item, "Option2", Get("Option2"));
                SeedHelper.Set(item, "Option3", Get("Option3"));
                SeedHelper.Set(item, "CorrectOptionIndex", Get("CorrectOptionIndex (0-3)"));
                SeedHelper.Set(item, "Points", Get("Points"));

                result.Add(item);
            }

            return result;
        }
    }
}
