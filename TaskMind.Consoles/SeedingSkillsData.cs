using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingSkillsData
    {
        public const string SheetName = "Skills";

        public static IReadOnlyList<SkillsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<SkillsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new SkillsSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    SkillName = GetString(row, firstColumn + 1),
                    NormalizedName = GetString(row, firstColumn + 2),
                    Category = GetString(row, firstColumn + 3),
                    IsApproved = GetString(row, firstColumn + 4),
                    SuggestedBy = GetString(row, firstColumn + 5),
                    Status = GetString(row, firstColumn + 6),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class SkillsSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string SkillName { get; set; } = string.Empty;
        public string NormalizedName { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string IsApproved { get; set; } = string.Empty;
        public string SuggestedBy { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }
}
