using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingJobPostingsData
    {
        public const string SheetName = "JobPostings";

        public static IReadOnlyList<JobPostingsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<JobPostingsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new JobPostingsSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    CompanyId = GetString(row, firstColumn + 1),
                    Title = GetString(row, firstColumn + 2),
                    Description = GetString(row, firstColumn + 3),
                    Location = GetString(row, firstColumn + 4),
                    EmploymentType = GetString(row, firstColumn + 5),
                    Position = GetString(row, firstColumn + 6),
                    WorkingTime = GetString(row, firstColumn + 7),
                    SalaryMinVND = GetString(row, firstColumn + 8),
                    SalaryMaxVND = GetString(row, firstColumn + 9),
                    Benefits = GetString(row, firstColumn + 10),
                    Requirements = GetString(row, firstColumn + 11),
                    PostingStatus = GetString(row, firstColumn + 12),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class JobPostingsSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string CompanyId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string EmploymentType { get; set; } = string.Empty;
        public string Position { get; set; } = string.Empty;
        public string WorkingTime { get; set; } = string.Empty;
        public string SalaryMinVND { get; set; } = string.Empty;
        public string SalaryMaxVND { get; set; } = string.Empty;
        public string Benefits { get; set; } = string.Empty;
        public string Requirements { get; set; } = string.Empty;
        public string PostingStatus { get; set; } = string.Empty;
    }
}
