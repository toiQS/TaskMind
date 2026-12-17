using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingServicePackagesData
    {
        public const string SheetName = "ServicePackages";

        public static IReadOnlyList<ServicePackagesSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<ServicePackagesSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new ServicePackagesSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    PackageCode = GetString(row, firstColumn + 1),
                    Name = GetString(row, firstColumn + 2),
                    Scope = GetString(row, firstColumn + 3),
                    PriceAmount = GetString(row, firstColumn + 4),
                    Currency = GetString(row, firstColumn + 5),
                    BillingCycle = GetString(row, firstColumn + 6),
                    IsActive = GetString(row, firstColumn + 7),
                    BenefitsPipeSeparated = GetString(row, firstColumn + 8),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class ServicePackagesSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string PackageCode { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Scope { get; set; } = string.Empty;
        public string PriceAmount { get; set; } = string.Empty;
        public string Currency { get; set; } = string.Empty;
        public string BillingCycle { get; set; } = string.Empty;
        public string IsActive { get; set; } = string.Empty;
        public string BenefitsPipeSeparated { get; set; } = string.Empty;
    }
}
