using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingRelatedSkillsData
    {
        public const string SheetName = "RelatedSkills";

        public static IReadOnlyList<RelatedSkillsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<RelatedSkillsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new RelatedSkillsSeedRow
                {
                    SkillOwnerId = GetString(row, firstColumn + 0),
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

    public sealed class RelatedSkillsSeedRow
    {
        public string SkillOwnerId { get; set; } = string.Empty;
        public string SkillId { get; set; } = string.Empty;
    }
}
