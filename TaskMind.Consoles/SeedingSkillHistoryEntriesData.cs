using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingSkillHistoryEntriesData
    {
        public const string SheetName = "SkillHistoryEntries";

        public static IReadOnlyList<SkillHistoryEntriesSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<SkillHistoryEntriesSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new SkillHistoryEntriesSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    UserId = GetString(row, firstColumn + 1),
                    SkillId = GetString(row, firstColumn + 2),
                    ChangeSource = GetString(row, firstColumn + 3),
                    LevelBefore = GetString(row, firstColumn + 4),
                    LevelAfter = GetString(row, firstColumn + 5),
                    IsNewlyAdded = GetString(row, firstColumn + 6),
                    ResponsibleAccountId = GetString(row, firstColumn + 7),
                    CompanyId = GetString(row, firstColumn + 8),
                    ProjectId = GetString(row, firstColumn + 9),
                    TenureStartUtc = GetString(row, firstColumn + 10),
                    TenureEndUtc = GetString(row, firstColumn + 11),
                    EvidenceDescription = GetString(row, firstColumn + 12),
                    RelatedSubmissionId = GetString(row, firstColumn + 13),
                    RelatedRequestId = GetString(row, firstColumn + 14),
                    Outcome = GetString(row, firstColumn + 15),
                    RejectionReason = GetString(row, firstColumn + 16),
                    CreatedAtUtc = GetString(row, firstColumn + 17),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class SkillHistoryEntriesSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string SkillId { get; set; } = string.Empty;
        public string ChangeSource { get; set; } = string.Empty;
        public string LevelBefore { get; set; } = string.Empty;
        public string LevelAfter { get; set; } = string.Empty;
        public string IsNewlyAdded { get; set; } = string.Empty;
        public string ResponsibleAccountId { get; set; } = string.Empty;
        public string CompanyId { get; set; } = string.Empty;
        public string ProjectId { get; set; } = string.Empty;
        public string TenureStartUtc { get; set; } = string.Empty;
        public string TenureEndUtc { get; set; } = string.Empty;
        public string EvidenceDescription { get; set; } = string.Empty;
        public string RelatedSubmissionId { get; set; } = string.Empty;
        public string RelatedRequestId { get; set; } = string.Empty;
        public string Outcome { get; set; } = string.Empty;
        public string RejectionReason { get; set; } = string.Empty;
        public string CreatedAtUtc { get; set; } = string.Empty;
    }
}
