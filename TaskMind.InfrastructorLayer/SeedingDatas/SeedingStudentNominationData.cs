using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingStudentNominationData
    {
        public const string SheetName = "StudentNominations";

        public static List<StudentNomination> Read(IXLWorksheet sheet)
        {
            var result = new List<StudentNomination>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<StudentNomination>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "SchoolId", Get("SchoolId"));
                SeedHelper.Set(item, "StudentId", Get("StudentId"));
                SeedHelper.Set(item, "TeacherId", Get("TeacherId"));
                SeedHelper.Set(item, "TargetCompanyId", Get("TargetCompanyId"));
                SeedHelper.Set(item, "CreatedByAccountId", Get("CreatedByAccountId"));
                SeedHelper.Set(item, "TargetPosition", Get("TargetPosition"));
                SeedHelper.Set(item, "Skills", Get("Skills"));
                SeedHelper.Set(item, "Achievement", Get("Achievement"));
                SeedHelper.Set(item, "Source", Get("Source"));
                SeedHelper.Set(item, "WorkflowStatus", Get("WorkflowStatus"));
                SeedHelper.Set(item, "DecisionReason", Get("DecisionReason"));
                SeedHelper.Set(item, "StudentConsentConfirmed", Get("StudentConsentConfirmed"));

                result.Add(item);
            }

            return result;
        }
    }
}
