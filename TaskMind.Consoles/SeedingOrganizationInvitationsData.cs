using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingOrganizationInvitationsData
    {
        public const string SheetName = "OrganizationInvitations";

        public static IReadOnlyList<OrganizationInvitationsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<OrganizationInvitationsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new OrganizationInvitationsSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    OrganizationId = GetString(row, firstColumn + 1),
                    InvitedUserId = GetString(row, firstColumn + 2),
                    InvitedByAccountId = GetString(row, firstColumn + 3),
                    Email = GetString(row, firstColumn + 4),
                    TokenHash = GetString(row, firstColumn + 5),
                    MemberType = GetString(row, firstColumn + 6),
                    InvitationStatus = GetString(row, firstColumn + 7),
                    ExpiresAtUtc = GetString(row, firstColumn + 8),
                    AcceptedAtUtc = GetString(row, firstColumn + 9),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class OrganizationInvitationsSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string OrganizationId { get; set; } = string.Empty;
        public string InvitedUserId { get; set; } = string.Empty;
        public string InvitedByAccountId { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string TokenHash { get; set; } = string.Empty;
        public string MemberType { get; set; } = string.Empty;
        public string InvitationStatus { get; set; } = string.Empty;
        public string ExpiresAtUtc { get; set; } = string.Empty;
        public string AcceptedAtUtc { get; set; } = string.Empty;
    }
}
