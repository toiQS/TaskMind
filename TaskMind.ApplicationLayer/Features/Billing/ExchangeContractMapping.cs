using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Billing;

internal static class ExchangeContractMapping
{
    /// <summary>Maps the source entity to its application response model.</summary>
    public static ExchangeContractDto ToDto(ExchangeContract item) => new(
        item.Id,
        item.ProjectId,
        item.PartyAAccountId,
        item.PartyBAccountId,
        item.ContractValue.Amount,
        item.ContractValue.Currency,
        item.PaymentType.ToString(),
        item.ServiceFeePercent,
        item.ContractStatus.ToString(),
        item.CreateAt);
}
