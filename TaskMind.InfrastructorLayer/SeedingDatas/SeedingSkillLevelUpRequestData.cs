using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingSkillLevelUpRequestData
    {
        public const string SheetName = "SkillLevelUpRequests";

        public static List<SkillLevelUpRequest> Read(IXLWorksheet sheet)
        {
            var result = new List<SkillLevelUpRequest>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<SkillLevelUpRequest>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "UserId", Get("UserId"));
                SeedHelper.Set(item, "SkillId", Get("SkillId"));
                SeedHelper.Set(item, "CurrentLevel", Get("CurrentLevel"));
                SeedHelper.Set(item, "ApproverAccountId", Get("ApproverAccountId"));
                SeedHelper.Set(item, "RequestType", Get("RequestType"));
                SeedHelper.Set(item, "SubmissionId", Get("SubmissionId"));
                SeedHelper.Set(item, "RequestStatus", Get("RequestStatus"));
                SeedHelper.Set(item, "RejectionReason", Get("RejectionReason"));

                result.Add(item);
            }

            return result;
        }
    }
}
