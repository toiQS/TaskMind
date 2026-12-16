namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Carries the fields required to create a exchange contract.</summary>
public sealed record CreateExchangeContractRequest(
    Guid PartyBAccountId,
    decimal ContractValue,
    string PaymentType,
    decimal ServiceFeePercent,
    string Currency = "VND");
