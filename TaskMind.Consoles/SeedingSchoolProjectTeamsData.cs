using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingSchoolProjectTeamsData
    {
        public const string SheetName = "SchoolProjectTeams";

        public static IReadOnlyList<SchoolProjectTeamsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<SchoolProjectTeamsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new SchoolProjectTeamsSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    TopicId = GetString(row, firstColumn + 1),
                    LeaderStudentId = GetString(row, firstColumn + 2),
                    LeaderCode = GetString(row, firstColumn + 3),
                    LeaderName = GetString(row, firstColumn + 4),
                    SubmittedAtUtc = GetString(row, firstColumn + 5),
                    Status = GetString(row, firstColumn + 6),
                    ReviewNote = GetString(row, firstColumn + 7),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class SchoolProjectTeamsSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string TopicId { get; set; } = string.Empty;
        public string LeaderStudentId { get; set; } = string.Empty;
        public string LeaderCode { get; set; } = string.Empty;
        public string LeaderName { get; set; } = string.Empty;
        public string SubmittedAtUtc { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string ReviewNote { get; set; } = string.Empty;
    }
}
