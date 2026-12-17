using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingSkillProfileRecordsData
    {
        public const string SheetName = "SkillProfileRecords";

        public static IReadOnlyList<SkillProfileRecordsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<SkillProfileRecordsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new SkillProfileRecordsSeedRow
                {
                    SkillProfileUserIdUserId = GetString(row, firstColumn + 0),
                    SkillId = GetString(row, firstColumn + 1),
                    Skill = GetString(row, firstColumn + 2),
                    Level = GetString(row, firstColumn + 3),
                    LevelCodeEnumInt = GetString(row, firstColumn + 4),
                    RankBusinessOrder = GetString(row, firstColumn + 5),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class SkillProfileRecordsSeedRow
    {
        public string SkillProfileUserIdUserId { get; set; } = string.Empty;
        public string SkillId { get; set; } = string.Empty;
        public string Skill { get; set; } = string.Empty;
        public string Level { get; set; } = string.Empty;
        public string LevelCodeEnumInt { get; set; } = string.Empty;
        public string RankBusinessOrder { get; set; } = string.Empty;
    }
}
