using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingTeachersData
    {
        public const string SheetName = "Teachers";

        public static IReadOnlyList<TeachersSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<TeachersSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new TeachersSeedRow
                {
                    AccountId = GetString(row, firstColumn + 0),
                    LinkedUserId = GetString(row, firstColumn + 1),
                    SchoolId = GetString(row, firstColumn + 2),
                    IsActive = GetString(row, firstColumn + 3),
                    JoinedAtUtc = GetString(row, firstColumn + 4),
                    LeftAtUtc = GetString(row, firstColumn + 5),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class TeachersSeedRow
    {
        public string AccountId { get; set; } = string.Empty;
        public string LinkedUserId { get; set; } = string.Empty;
        public string SchoolId { get; set; } = string.Empty;
        public string IsActive { get; set; } = string.Empty;
        public string JoinedAtUtc { get; set; } = string.Empty;
        public string LeftAtUtc { get; set; } = string.Empty;
    }
}
