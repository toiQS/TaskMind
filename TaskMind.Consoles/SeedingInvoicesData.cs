using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingInvoicesData
    {
        public const string SheetName = "Invoices";

        public static IReadOnlyList<InvoicesSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<InvoicesSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new InvoicesSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    SourceType = GetString(row, firstColumn + 1),
                    SourceRefId = GetString(row, firstColumn + 2),
                    AmountFormulaForExchangeFee = GetString(row, firstColumn + 3),
                    Currency = GetString(row, firstColumn + 4),
                    InvoiceStatus = GetString(row, firstColumn + 5),
                    PaidAtUtc = GetString(row, firstColumn + 6),
                    CreatedAtUtc = GetString(row, firstColumn + 7),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class InvoicesSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string SourceType { get; set; } = string.Empty;
        public string SourceRefId { get; set; } = string.Empty;
        public string AmountFormulaForExchangeFee { get; set; } = string.Empty;
        public string Currency { get; set; } = string.Empty;
        public string InvoiceStatus { get; set; } = string.Empty;
        public string PaidAtUtc { get; set; } = string.Empty;
        public string CreatedAtUtc { get; set; } = string.Empty;
    }
}
