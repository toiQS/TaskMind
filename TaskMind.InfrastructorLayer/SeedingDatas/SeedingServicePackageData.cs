using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingServicePackageData
    {
        public const string SheetName = "ServicePackages";

        public static List<ServicePackage> Read(IXLWorksheet sheet)
        {
            var result = new List<ServicePackage>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<ServicePackage>();
                SeedHelper.Set(item, "Id", Get("Id"), Get("Currency"));
                SeedHelper.Set(item, "PackageCode", Get("PackageCode"), Get("Currency"));
                SeedHelper.Set(item, "Name", Get("Name"), Get("Currency"));
                SeedHelper.Set(item, "Scope", Get("Scope"), Get("Currency"));
                SeedHelper.Set(item, "Price", Get("Price Amount"), Get("Currency"));
                // Cột "Currency": không có property tương ứng
                SeedHelper.Set(item, "BillingCycle", Get("BillingCycle"), Get("Currency"));
                SeedHelper.Set(item, "IsActive", Get("IsActive"), Get("Currency"));
                // Cột "Benefits (pipe-separated)": không có property tương ứng

                result.Add(item);
            }

            return result;
        }
    }
}
