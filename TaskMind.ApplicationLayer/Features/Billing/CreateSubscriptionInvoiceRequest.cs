namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Carries the fields required to create a subscription invoice.</summary>
public sealed record CreateSubscriptionInvoiceRequest(decimal Amount, string Currency = "VND");
