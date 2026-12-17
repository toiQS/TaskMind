using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingExchangeContractData
    {
        public const string SheetName = "ExchangeContracts";

        public static List<ExchangeContract> Read(IXLWorksheet sheet)
        {
            var result = new List<ExchangeContract>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<ExchangeContract>();
                SeedHelper.Set(item, "Id", Get("Id"), Get("Currency"));
                SeedHelper.Set(item, "ProjectId", Get("ProjectId"), Get("Currency"));
                SeedHelper.Set(item, "PartyAAccountId", Get("PartyAAccountId"), Get("Currency"));
                SeedHelper.Set(item, "PartyBAccountId", Get("PartyBAccountId"), Get("Currency"));
                SeedHelper.Set(item, "ContractValue", Get("ContractValue"), Get("Currency"));
                // Cột "Currency": không có property tương ứng
                SeedHelper.Set(item, "PaymentType", Get("PaymentType"), Get("Currency"));
                SeedHelper.Set(item, "ServiceFeePercent", Get("ServiceFeePercent"), Get("Currency"));
                SeedHelper.Set(item, "ContractStatus", Get("ContractStatus"), Get("Currency"));
                SeedHelper.Set(item, "CreatedAtUtc", Get("CreatedAtUtc"), Get("Currency"));

                result.Add(item);
            }

            return result;
        }
    }
}
