using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingSubmissionAnswersData
    {
        public const string SheetName = "SubmissionAnswers";

        public static IReadOnlyList<SubmissionAnswersSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<SubmissionAnswersSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new SubmissionAnswersSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    SubmissionId = GetString(row, firstColumn + 1),
                    QuestionId = GetString(row, firstColumn + 2),
                    SelectedOptionIndex = GetString(row, firstColumn + 3),
                    Points = GetString(row, firstColumn + 4),
                    EarnedPoints = GetString(row, firstColumn + 5),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class SubmissionAnswersSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string SubmissionId { get; set; } = string.Empty;
        public string QuestionId { get; set; } = string.Empty;
        public string SelectedOptionIndex { get; set; } = string.Empty;
        public string Points { get; set; } = string.Empty;
        public string EarnedPoints { get; set; } = string.Empty;
    }
}
