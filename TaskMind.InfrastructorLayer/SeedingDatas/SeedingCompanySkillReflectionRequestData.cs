using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingCompanySkillReflectionRequestData
    {
        public const string SheetName = "CompanySkillReflectionRequests";

        public static List<CompanySkillReflectionRequest> Read(IXLWorksheet sheet)
        {
            var result = new List<CompanySkillReflectionRequest>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<CompanySkillReflectionRequest>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "CompanyId", Get("CompanyId"));
                SeedHelper.Set(item, "UserId", Get("UserId"));
                SeedHelper.Set(item, "StaffAccountId", Get("StaffAccountId"));
                SeedHelper.Set(item, "SkillId", Get("SkillId"));
                SeedHelper.Set(item, "ReflectionType", Get("ReflectionType"));
                SeedHelper.Set(item, "ProposedLevel", Get("ProposedLevel"));
                SeedHelper.Set(item, "CurrentLevelAtRequest", Get("CurrentLevelAtRequest"));
                SeedHelper.Set(item, "ProjectId", Get("ProjectId"));
                SeedHelper.Set(item, "EvidenceDescription", Get("EvidenceDescription"));
                SeedHelper.Set(item, "IncidentFrequency", Get("IncidentFrequency"));
                SeedHelper.Set(item, "ResponsibleAccountId", Get("ResponsibleAccountId"));
                SeedHelper.Set(item, "RequestStatus", Get("RequestStatus"));
                SeedHelper.Set(item, "AssignedTestPaperId", Get("AssignedTestPaperId"));
                SeedHelper.Set(item, "VerificationSubmissionId", Get("VerificationSubmissionId"));
                SeedHelper.Set(item, "ResultLevel", Get("ResultLevel"));
                SeedHelper.Set(item, "RejectionReason", Get("RejectionReason"));
                SeedHelper.Set(item, "CreatedAtUtc", Get("CreatedAtUtc"));
                SeedHelper.Set(item, "ResolvedAtUtc", Get("ResolvedAtUtc"));

                result.Add(item);
            }

            return result;
        }
    }
}
