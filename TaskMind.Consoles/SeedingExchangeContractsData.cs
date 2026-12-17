using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingExchangeContractsData
    {
        public const string SheetName = "ExchangeContracts";

        public static IReadOnlyList<ExchangeContractsSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<ExchangeContractsSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new ExchangeContractsSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    ProjectId = GetString(row, firstColumn + 1),
                    PartyAAccountId = GetString(row, firstColumn + 2),
                    PartyBAccountId = GetString(row, firstColumn + 3),
                    ContractValue = GetString(row, firstColumn + 4),
                    Currency = GetString(row, firstColumn + 5),
                    PaymentType = GetString(row, firstColumn + 6),
                    ServiceFeePercent = GetString(row, firstColumn + 7),
                    ContractStatus = GetString(row, firstColumn + 8),
                    CreatedAtUtc = GetString(row, firstColumn + 9),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class ExchangeContractsSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string ProjectId { get; set; } = string.Empty;
        public string PartyAAccountId { get; set; } = string.Empty;
        public string PartyBAccountId { get; set; } = string.Empty;
        public string ContractValue { get; set; } = string.Empty;
        public string Currency { get; set; } = string.Empty;
        public string PaymentType { get; set; } = string.Empty;
        public string ServiceFeePercent { get; set; } = string.Empty;
        public string ContractStatus { get; set; } = string.Empty;
        public string CreatedAtUtc { get; set; } = string.Empty;
    }
}
