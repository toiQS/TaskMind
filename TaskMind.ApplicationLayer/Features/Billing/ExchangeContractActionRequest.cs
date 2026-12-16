namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Carries the fields required to apply an action to an exchange contract.</summary>
public sealed record ExchangeContractActionRequest(string? Reason);
