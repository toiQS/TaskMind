using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingSkillLevelUpRequestsData
    {
        public const string SheetName = "SkillLevelUpRequests";

        public static IReadOnlyList<SkillLevelUpRequestsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<SkillLevelUpRequestsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new SkillLevelUpRequestsSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    UserId = GetString(row, firstColumn + 1),
                    SkillId = GetString(row, firstColumn + 2),
                    CurrentLevel = GetString(row, firstColumn + 3),
                    ApproverAccountId = GetString(row, firstColumn + 4),
                    RequestType = GetString(row, firstColumn + 5),
                    SubmissionId = GetString(row, firstColumn + 6),
                    RequestStatus = GetString(row, firstColumn + 7),
                    RejectionReason = GetString(row, firstColumn + 8),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class SkillLevelUpRequestsSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string SkillId { get; set; } = string.Empty;
        public string CurrentLevel { get; set; } = string.Empty;
        public string ApproverAccountId { get; set; } = string.Empty;
        public string RequestType { get; set; } = string.Empty;
        public string SubmissionId { get; set; } = string.Empty;
        public string RequestStatus { get; set; } = string.Empty;
        public string RejectionReason { get; set; } = string.Empty;
    }
}
