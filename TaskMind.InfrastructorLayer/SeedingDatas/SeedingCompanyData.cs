using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.ObjectValues;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingCompanyData
    {
        public const string SheetName = "Companies";

        public static List<Company> Read(IXLWorksheet sheet)
        {
            var result = new List<Company>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<Company>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "CompanyName", Get("CompanyName"));
                SeedHelper.Set(item, "TaxCode", Get("TaxCode"));
                SeedHelper.Set(item, "Field", Get("Field"));
                SeedHelper.Set(item, "Email", Get("Email"));
                SeedHelper.Set(item, "Phone", Get("Phone"));
                SeedHelper.Set(item, "IsVerified", Get("IsVerified"));
                SeedHelper.Set(item, "Status", Get("Status"));
                SeedHelper.Set(item, "MembershipPackage", Get("MembershipPackage"));
                SeedHelper.Set(item, "RequestedByUserId", Get("RequestedByUserId"));
                SeedHelper.Set(item, "JoinDate", Get("JoinDate"));
                SeedHelper.Set(item, "Address", new Address(Get("Street"), Get("City"), Get("Country")));

                result.Add(item);
            }

            return result;
        }
    }
}
