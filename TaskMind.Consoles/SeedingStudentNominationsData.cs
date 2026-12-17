using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingStudentNominationsData
    {
        public const string SheetName = "StudentNominations";

        public static IReadOnlyList<StudentNominationsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<StudentNominationsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new StudentNominationsSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    SchoolId = GetString(row, firstColumn + 1),
                    StudentId = GetString(row, firstColumn + 2),
                    TeacherId = GetString(row, firstColumn + 3),
                    TargetCompanyId = GetString(row, firstColumn + 4),
                    CreatedByAccountId = GetString(row, firstColumn + 5),
                    TargetPosition = GetString(row, firstColumn + 6),
                    Skills = GetString(row, firstColumn + 7),
                    Achievement = GetString(row, firstColumn + 8),
                    Source = GetString(row, firstColumn + 9),
                    WorkflowStatus = GetString(row, firstColumn + 10),
                    DecisionReason = GetString(row, firstColumn + 11),
                    StudentConsentConfirmed = GetString(row, firstColumn + 12),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class StudentNominationsSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string SchoolId { get; set; } = string.Empty;
        public string StudentId { get; set; } = string.Empty;
        public string TeacherId { get; set; } = string.Empty;
        public string TargetCompanyId { get; set; } = string.Empty;
        public string CreatedByAccountId { get; set; } = string.Empty;
        public string TargetPosition { get; set; } = string.Empty;
        public string Skills { get; set; } = string.Empty;
        public string Achievement { get; set; } = string.Empty;
        public string Source { get; set; } = string.Empty;
        public string WorkflowStatus { get; set; } = string.Empty;
        public string DecisionReason { get; set; } = string.Empty;
        public string StudentConsentConfirmed { get; set; } = string.Empty;
    }
}
