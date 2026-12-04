namespace TaskMind.ApplicationLayer.Features.Billing;

public sealed record CreateExchangeContractRequest(
    Guid PartyBAccountId,
    decimal ContractValue,
    string PaymentType,
    decimal ServiceFeePercent,
    string Currency = "VND");
