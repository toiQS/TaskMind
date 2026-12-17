using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingSchoolsData
    {
        public const string SheetName = "Schools";

        public static IReadOnlyList<SchoolsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<SchoolsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new SchoolsSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    SchoolName = GetString(row, firstColumn + 1),
                    Field = GetString(row, firstColumn + 2),
                    Email = GetString(row, firstColumn + 3),
                    Phone = GetString(row, firstColumn + 4),
                    Street = GetString(row, firstColumn + 5),
                    City = GetString(row, firstColumn + 6),
                    Country = GetString(row, firstColumn + 7),
                    IsVerified = GetString(row, firstColumn + 8),
                    Status = GetString(row, firstColumn + 9),
                    MembershipPackage = GetString(row, firstColumn + 10),
                    RequestedByUserId = GetString(row, firstColumn + 11),
                    JoinDate = GetString(row, firstColumn + 12),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class SchoolsSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string SchoolName { get; set; } = string.Empty;
        public string Field { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Street { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
        public string IsVerified { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string MembershipPackage { get; set; } = string.Empty;
        public string RequestedByUserId { get; set; } = string.Empty;
        public string JoinDate { get; set; } = string.Empty;
    }
}
