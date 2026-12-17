using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingCompanyCollaborationRequestData
    {
        public const string SheetName = "CompanyCollaborationRequests";

        public static List<CompanyCollaborationRequest> Read(IXLWorksheet sheet)
        {
            var result = new List<CompanyCollaborationRequest>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<CompanyCollaborationRequest>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "SenderCompanyId", Get("SenderCompanyId"));
                SeedHelper.Set(item, "RecipientCompanyId", Get("RecipientCompanyId"));
                SeedHelper.Set(item, "ProjectId", Get("ProjectId"));
                SeedHelper.Set(item, "Type", Get("Type"));
                SeedHelper.Set(item, "WorkflowStatus", Get("WorkflowStatus"));
                SeedHelper.Set(item, "Title", Get("Title"));
                SeedHelper.Set(item, "Description", Get("Description"));
                SeedHelper.Set(item, "DecisionReason", Get("DecisionReason"));
                SeedHelper.Set(item, "CreatedAtUtc", Get("CreatedAtUtc"));

                result.Add(item);
            }

            return result;
        }
    }
}
