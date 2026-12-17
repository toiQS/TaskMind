using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingStaffsData
    {
        public const string SheetName = "Staffs";

        public static IReadOnlyList<StaffsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<StaffsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new StaffsSeedRow
                {
                    AccountId = GetString(row, firstColumn + 0),
                    LinkedUserId = GetString(row, firstColumn + 1),
                    CompanyId = GetString(row, firstColumn + 2),
                    IsActive = GetString(row, firstColumn + 3),
                    CanManageRecruitment = GetString(row, firstColumn + 4),
                    JoinedAtUtc = GetString(row, firstColumn + 5),
                    LeftAtUtc = GetString(row, firstColumn + 6),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class StaffsSeedRow
    {
        public string AccountId { get; set; } = string.Empty;
        public string LinkedUserId { get; set; } = string.Empty;
        public string CompanyId { get; set; } = string.Empty;
        public string IsActive { get; set; } = string.Empty;
        public string CanManageRecruitment { get; set; } = string.Empty;
        public string JoinedAtUtc { get; set; } = string.Empty;
        public string LeftAtUtc { get; set; } = string.Empty;
    }
}
