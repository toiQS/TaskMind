using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingTestQuestionsData
    {
        public const string SheetName = "TestQuestions";

        public static IReadOnlyList<TestQuestionsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<TestQuestionsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new TestQuestionsSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    TestPaperId = GetString(row, firstColumn + 1),
                    Prompt = GetString(row, firstColumn + 2),
                    Option0 = GetString(row, firstColumn + 3),
                    Option1 = GetString(row, firstColumn + 4),
                    Option2 = GetString(row, firstColumn + 5),
                    Option3 = GetString(row, firstColumn + 6),
                    CorrectOptionIndex03 = GetString(row, firstColumn + 7),
                    Points = GetString(row, firstColumn + 8),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class TestQuestionsSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string TestPaperId { get; set; } = string.Empty;
        public string Prompt { get; set; } = string.Empty;
        public string Option0 { get; set; } = string.Empty;
        public string Option1 { get; set; } = string.Empty;
        public string Option2 { get; set; } = string.Empty;
        public string Option3 { get; set; } = string.Empty;
        public string CorrectOptionIndex03 { get; set; } = string.Empty;
        public string Points { get; set; } = string.Empty;
    }
}
