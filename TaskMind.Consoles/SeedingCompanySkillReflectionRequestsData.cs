using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingCompanySkillReflectionRequestsData
    {
        public const string SheetName = "CompanySkillReflectionRequests";

        public static IReadOnlyList<CompanySkillReflectionRequestsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<CompanySkillReflectionRequestsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new CompanySkillReflectionRequestsSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    CompanyId = GetString(row, firstColumn + 1),
                    UserId = GetString(row, firstColumn + 2),
                    StaffAccountId = GetString(row, firstColumn + 3),
                    SkillId = GetString(row, firstColumn + 4),
                    ReflectionType = GetString(row, firstColumn + 5),
                    ProposedLevel = GetString(row, firstColumn + 6),
                    CurrentLevelAtRequest = GetString(row, firstColumn + 7),
                    ProjectId = GetString(row, firstColumn + 8),
                    EvidenceDescription = GetString(row, firstColumn + 9),
                    IncidentFrequency = GetString(row, firstColumn + 10),
                    ResponsibleAccountId = GetString(row, firstColumn + 11),
                    RequestStatus = GetString(row, firstColumn + 12),
                    AssignedTestPaperId = GetString(row, firstColumn + 13),
                    VerificationSubmissionId = GetString(row, firstColumn + 14),
                    ResultLevel = GetString(row, firstColumn + 15),
                    RejectionReason = GetString(row, firstColumn + 16),
                    CreatedAtUtc = GetString(row, firstColumn + 17),
                    ResolvedAtUtc = GetString(row, firstColumn + 18),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class CompanySkillReflectionRequestsSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string CompanyId { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string StaffAccountId { get; set; } = string.Empty;
        public string SkillId { get; set; } = string.Empty;
        public string ReflectionType { get; set; } = string.Empty;
        public string ProposedLevel { get; set; } = string.Empty;
        public string CurrentLevelAtRequest { get; set; } = string.Empty;
        public string ProjectId { get; set; } = string.Empty;
        public string EvidenceDescription { get; set; } = string.Empty;
        public string IncidentFrequency { get; set; } = string.Empty;
        public string ResponsibleAccountId { get; set; } = string.Empty;
        public string RequestStatus { get; set; } = string.Empty;
        public string AssignedTestPaperId { get; set; } = string.Empty;
        public string VerificationSubmissionId { get; set; } = string.Empty;
        public string ResultLevel { get; set; } = string.Empty;
        public string RejectionReason { get; set; } = string.Empty;
        public string CreatedAtUtc { get; set; } = string.Empty;
        public string ResolvedAtUtc { get; set; } = string.Empty;
    }
}
