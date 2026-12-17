using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingSkillEndorsementData
    {
        public const string SheetName = "SkillEndorsements";

        public static List<SkillEndorsement> Read(IXLWorksheet sheet)
        {
            var result = new List<SkillEndorsement>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<SkillEndorsement>();
                // Cột "SkillProfileUserId": không có property tương ứng
                // Cột "SkillId": không có property tương ứng
                SeedHelper.Set(item, "AccountId", Get("EndorserAccountId"));

                result.Add(item);
            }

            return result;
        }
    }
}
