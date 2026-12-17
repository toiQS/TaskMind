using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingSkillData
    {
        public const string SheetName = "Skills";

        public static List<Skill> Read(IXLWorksheet sheet)
        {
            var result = new List<Skill>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<Skill>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "SkillName", Get("SkillName"));
                SeedHelper.Set(item, "NormalizedName", Get("NormalizedName"));
                SeedHelper.Set(item, "Category", Get("Category"));
                SeedHelper.Set(item, "IsApproved", Get("IsApproved"));
                SeedHelper.Set(item, "SuggestedBy", Get("SuggestedBy"));
                SeedHelper.Set(item, "Status", Get("Status"));

                result.Add(item);
            }

            return result;
        }
    }
}
