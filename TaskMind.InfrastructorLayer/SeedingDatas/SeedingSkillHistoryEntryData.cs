using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingSkillHistoryEntryData
    {
        public const string SheetName = "SkillHistoryEntries";

        public static List<SkillHistoryEntry> Read(IXLWorksheet sheet)
        {
            var result = new List<SkillHistoryEntry>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<SkillHistoryEntry>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "UserId", Get("UserId"));
                SeedHelper.Set(item, "SkillId", Get("SkillId"));
                SeedHelper.Set(item, "ChangeSource", Get("ChangeSource"));
                SeedHelper.Set(item, "LevelBefore", Get("LevelBefore"));
                SeedHelper.Set(item, "LevelAfter", Get("LevelAfter"));
                SeedHelper.Set(item, "IsNewlyAdded", Get("IsNewlyAdded"));
                SeedHelper.Set(item, "ResponsibleAccountId", Get("ResponsibleAccountId"));
                SeedHelper.Set(item, "CompanyId", Get("CompanyId"));
                SeedHelper.Set(item, "ProjectId", Get("ProjectId"));
                SeedHelper.Set(item, "TenureStartUtc", Get("TenureStartUtc"));
                SeedHelper.Set(item, "TenureEndUtc", Get("TenureEndUtc"));
                SeedHelper.Set(item, "EvidenceDescription", Get("EvidenceDescription"));
                SeedHelper.Set(item, "RelatedSubmissionId", Get("RelatedSubmissionId"));
                SeedHelper.Set(item, "RelatedRequestId", Get("RelatedRequestId"));
                SeedHelper.Set(item, "Outcome", Get("Outcome"));
                SeedHelper.Set(item, "RejectionReason", Get("RejectionReason"));
                SeedHelper.Set(item, "CreatedAtUtc", Get("CreatedAtUtc"));

                result.Add(item);
            }

            return result;
        }
    }
}
