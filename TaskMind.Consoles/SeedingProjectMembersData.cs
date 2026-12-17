using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingProjectMembersData
    {
        public const string SheetName = "ProjectMembers";

        public static IReadOnlyList<ProjectMembersSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<ProjectMembersSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new ProjectMembersSeedRow
                {
                    ProjectId = GetString(row, firstColumn + 0),
                    AccountId = GetString(row, firstColumn + 1),
                    Role = GetString(row, firstColumn + 2),
                    JoinedAt = GetString(row, firstColumn + 3),
                    LeftAt = GetString(row, firstColumn + 4),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class ProjectMembersSeedRow
    {
        public string ProjectId { get; set; } = string.Empty;
        public string AccountId { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string JoinedAt { get; set; } = string.Empty;
        public string LeftAt { get; set; } = string.Empty;
    }
}
