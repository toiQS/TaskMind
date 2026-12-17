using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingJobApplicationsData
    {
        public const string SheetName = "JobApplications";

        public static IReadOnlyList<JobApplicationsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<JobApplicationsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new JobApplicationsSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    JobPostingId = GetString(row, firstColumn + 1),
                    UserId = GetString(row, firstColumn + 2),
                    ResumeReference = GetString(row, firstColumn + 3),
                    CoverLetter = GetString(row, firstColumn + 4),
                    ApplicationStatus = GetString(row, firstColumn + 5),
                    AppliedAtUtc = GetString(row, firstColumn + 6),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class JobApplicationsSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string JobPostingId { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string ResumeReference { get; set; } = string.Empty;
        public string CoverLetter { get; set; } = string.Empty;
        public string ApplicationStatus { get; set; } = string.Empty;
        public string AppliedAtUtc { get; set; } = string.Empty;
    }
}
