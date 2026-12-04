namespace TaskMind.ApplicationLayer.Features.Billing;

public sealed record CreateSubscriptionInvoiceRequest(decimal Amount, string Currency = "VND");
