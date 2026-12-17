using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingMilestoneRequirementsData
    {
        public const string SheetName = "MilestoneRequirements";

        public static IReadOnlyList<MilestoneRequirementsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<MilestoneRequirementsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new MilestoneRequirementsSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    MilestoneId = GetString(row, firstColumn + 1),
                    ProjectId = GetString(row, firstColumn + 2),
                    Title = GetString(row, firstColumn + 3),
                    Weight110 = GetString(row, firstColumn + 4),
                    AssigneeAccountId = GetString(row, firstColumn + 5),
                    IsCompleted = GetString(row, firstColumn + 6),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class MilestoneRequirementsSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string MilestoneId { get; set; } = string.Empty;
        public string ProjectId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Weight110 { get; set; } = string.Empty;
        public string AssigneeAccountId { get; set; } = string.Empty;
        public string IsCompleted { get; set; } = string.Empty;
    }
}
