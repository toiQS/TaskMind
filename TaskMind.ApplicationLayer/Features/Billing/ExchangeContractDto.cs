namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Carries exchange contract data returned by application operations.</summary>
public sealed record ExchangeContractDto(
    Guid Id,
    Guid ProjectId,
    Guid PartyAAccountId,
    Guid PartyBAccountId,
    decimal ContractValue,
    string Currency,
    string PaymentType,
    decimal ServiceFeePercent,
    string Status,
    DateTimeOffset CreatedAtUtc);
