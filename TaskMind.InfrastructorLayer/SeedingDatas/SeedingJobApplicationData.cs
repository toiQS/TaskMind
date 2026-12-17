using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingJobApplicationData
    {
        public const string SheetName = "JobApplications";

        public static List<JobApplication> Read(IXLWorksheet sheet)
        {
            var result = new List<JobApplication>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<JobApplication>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "JobPostingId", Get("JobPostingId"));
                SeedHelper.Set(item, "UserId", Get("UserId"));
                SeedHelper.Set(item, "ResumeReference", Get("ResumeReference"));
                SeedHelper.Set(item, "CoverLetter", Get("CoverLetter"));
                SeedHelper.Set(item, "ApplicationStatus", Get("ApplicationStatus"));
                SeedHelper.Set(item, "AppliedAtUtc", Get("AppliedAtUtc"));

                result.Add(item);
            }

            return result;
        }
    }
}
