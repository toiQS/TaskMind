using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingRelatedSkillData
    {
        public const string SheetName = "RelatedSkills";

        public static List<Skill.RelatedSkill> Read(IXLWorksheet sheet)
        {
            var result = new List<Skill.RelatedSkill>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<Skill.RelatedSkill>();
                SeedHelper.Set(item, "SkillOwnerId", Get("SkillOwnerId"));
                SeedHelper.Set(item, "SkillId", Get("SkillId"));

                result.Add(item);
            }

            return result;
        }
    }
}
