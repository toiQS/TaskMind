using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingInvoiceData
    {
        public const string SheetName = "Invoices";

        public static List<Invoice> Read(IXLWorksheet sheet)
        {
            var result = new List<Invoice>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<Invoice>();
                SeedHelper.Set(item, "Id", Get("Id"), Get("Currency"));
                SeedHelper.Set(item, "SourceType", Get("SourceType"), Get("Currency"));
                SeedHelper.Set(item, "SourceRefId", Get("SourceRefId"), Get("Currency"));
                SeedHelper.Set(item, "Amount", Get("Amount (formula for ExchangeFee)"), Get("Currency"));
                // Cột "Currency": không có property tương ứng
                SeedHelper.Set(item, "InvoiceStatus", Get("InvoiceStatus"), Get("Currency"));
                SeedHelper.Set(item, "PaidAtUtc", Get("PaidAtUtc"), Get("Currency"));
                SeedHelper.Set(item, "CreatedAtUtc", Get("CreatedAtUtc"), Get("Currency"));

                result.Add(item);
            }

            return result;
        }
    }
}
