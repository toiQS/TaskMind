using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingSkillEndorsementsData
    {
        public const string SheetName = "SkillEndorsements";

        public static IReadOnlyList<SkillEndorsementsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<SkillEndorsementsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new SkillEndorsementsSeedRow
                {
                    SkillProfileUserId = GetString(row, firstColumn + 0),
                    SkillId = GetString(row, firstColumn + 1),
                    EndorserAccountId = GetString(row, firstColumn + 2),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class SkillEndorsementsSeedRow
    {
        public string SkillProfileUserId { get; set; } = string.Empty;
        public string SkillId { get; set; } = string.Empty;
        public string EndorserAccountId { get; set; } = string.Empty;
    }
}
