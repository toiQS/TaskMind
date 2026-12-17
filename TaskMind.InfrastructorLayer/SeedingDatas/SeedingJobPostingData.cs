using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingJobPostingData
    {
        public const string SheetName = "JobPostings";

        public static List<JobPosting> Read(IXLWorksheet sheet)
        {
            var result = new List<JobPosting>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<JobPosting>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "CompanyId", Get("CompanyId"));
                SeedHelper.Set(item, "Title", Get("Title"));
                SeedHelper.Set(item, "Description", Get("Description"));
                SeedHelper.Set(item, "Location", Get("Location"));
                SeedHelper.Set(item, "EmploymentType", Get("EmploymentType"));
                SeedHelper.Set(item, "Position", Get("Position"));
                SeedHelper.Set(item, "WorkingTime", Get("WorkingTime"));
                SeedHelper.Set(item, "SalaryMin", Get("SalaryMin (VND)"));
                SeedHelper.Set(item, "SalaryMax", Get("SalaryMax (VND)"));
                SeedHelper.Set(item, "Benefits", Get("Benefits"));
                SeedHelper.Set(item, "Requirements", Get("Requirements"));
                SeedHelper.Set(item, "PostingStatus", Get("PostingStatus"));

                result.Add(item);
            }

            return result;
        }
    }
}
