using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.ObjectValues;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingSchoolData
    {
        public const string SheetName = "Schools";

        public static List<School> Read(IXLWorksheet sheet)
        {
            var result = new List<School>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<School>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "SchoolName", Get("SchoolName"));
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
