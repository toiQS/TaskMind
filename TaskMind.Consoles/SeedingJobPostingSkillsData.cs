using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingJobPostingSkillsData
    {
        public const string SheetName = "JobPostingSkills";

        public static IReadOnlyList<JobPostingSkillsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<JobPostingSkillsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new JobPostingSkillsSeedRow
                {
                    JobPostingId = GetString(row, firstColumn + 0),
                    SkillId = GetString(row, firstColumn + 1),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class JobPostingSkillsSeedRow
    {
        public string JobPostingId { get; set; } = string.Empty;
        public string SkillId { get; set; } = string.Empty;
    }
}
