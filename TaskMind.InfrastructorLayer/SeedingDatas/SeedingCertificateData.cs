using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingCertificateData
    {
        public const string SheetName = "Certificates";

        public static List<Certificate> Read(IXLWorksheet sheet)
        {
            var result = new List<Certificate>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<Certificate>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "UserId", Get("UserId"));
                SeedHelper.Set(item, "SubmissionId", Get("SubmissionId"));
                SeedHelper.Set(item, "VerificationCode", Get("VerificationCode"));
                SeedHelper.Set(item, "IssuedAtUtc", Get("IssuedAtUtc"));

                result.Add(item);
            }

            return result;
        }
    }
}
