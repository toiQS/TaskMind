using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingSchoolProjectTeamMembersData
    {
        public const string SheetName = "SchoolProjectTeamMembers";

        public static IReadOnlyList<SchoolProjectTeamMembersSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<SchoolProjectTeamMembersSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new SchoolProjectTeamMembersSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    TeamId = GetString(row, firstColumn + 1),
                    StudentId = GetString(row, firstColumn + 2),
                    IsLeader = GetString(row, firstColumn + 3),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class SchoolProjectTeamMembersSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string TeamId { get; set; } = string.Empty;
        public string StudentId { get; set; } = string.Empty;
        public string IsLeader { get; set; } = string.Empty;
    }
}
