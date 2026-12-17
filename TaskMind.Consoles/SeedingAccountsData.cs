using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingAccountsData
    {
        public const string SheetName = "Accounts";

        public static IReadOnlyList<AccountsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<AccountsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new AccountsSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    Discriminator = GetString(row, firstColumn + 1),
                    Role = GetString(row, firstColumn + 2),
                    Email = GetString(row, firstColumn + 3),
                    CitizenId12Digits = GetString(row, firstColumn + 4),
                    PasswordPlainDemoOnly = GetString(row, firstColumn + 5),
                    PasswordHashBCrypt12Shared = GetString(row, firstColumn + 6),
                    FirstName = GetString(row, firstColumn + 7),
                    LastName = GetString(row, firstColumn + 8),
                    NickName = GetString(row, firstColumn + 9),
                    PhoneNumber = GetString(row, firstColumn + 10),
                    IsVerified = GetString(row, firstColumn + 11),
                    LinkedUserId = GetString(row, firstColumn + 12),
                    CompanyIdSchoolId = GetString(row, firstColumn + 13),
                    IsActive = GetString(row, firstColumn + 14),
                    LeftAtUtc = GetString(row, firstColumn + 15),
                    Status = GetString(row, firstColumn + 16),
                    CreatedAtUtc = GetString(row, firstColumn + 17),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class AccountsSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string Discriminator { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string CitizenId12Digits { get; set; } = string.Empty;
        public string PasswordPlainDemoOnly { get; set; } = string.Empty;
        public string PasswordHashBCrypt12Shared { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string NickName { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string IsVerified { get; set; } = string.Empty;
        public string LinkedUserId { get; set; } = string.Empty;
        public string CompanyIdSchoolId { get; set; } = string.Empty;
        public string IsActive { get; set; } = string.Empty;
        public string LeftAtUtc { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string CreatedAtUtc { get; set; } = string.Empty;
    }
}
