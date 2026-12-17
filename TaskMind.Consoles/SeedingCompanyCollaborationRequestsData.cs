using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingCompanyCollaborationRequestsData
    {
        public const string SheetName = "CompanyCollaborationRequests";

        public static IReadOnlyList<CompanyCollaborationRequestsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<CompanyCollaborationRequestsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new CompanyCollaborationRequestsSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    SenderCompanyId = GetString(row, firstColumn + 1),
                    RecipientCompanyId = GetString(row, firstColumn + 2),
                    ProjectId = GetString(row, firstColumn + 3),
                    Type = GetString(row, firstColumn + 4),
                    WorkflowStatus = GetString(row, firstColumn + 5),
                    Title = GetString(row, firstColumn + 6),
                    Description = GetString(row, firstColumn + 7),
                    DecisionReason = GetString(row, firstColumn + 8),
                    CreatedAtUtc = GetString(row, firstColumn + 9),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class CompanyCollaborationRequestsSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string SenderCompanyId { get; set; } = string.Empty;
        public string RecipientCompanyId { get; set; } = string.Empty;
        public string ProjectId { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string WorkflowStatus { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string DecisionReason { get; set; } = string.Empty;
        public string CreatedAtUtc { get; set; } = string.Empty;
    }
}
