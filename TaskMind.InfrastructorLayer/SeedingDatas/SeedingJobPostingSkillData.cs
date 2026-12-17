using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingJobPostingSkillData
    {
        public const string SheetName = "JobPostingSkills";

        public static List<JobPosting.JobPostingSkill> Read(IXLWorksheet sheet)
        {
            var result = new List<JobPosting.JobPostingSkill>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<JobPosting.JobPostingSkill>();
                // Cột "JobPostingId": không có property tương ứng
                SeedHelper.Set(item, "SkillId", Get("SkillId"));

                result.Add(item);
            }

            return result;
        }
    }
}
