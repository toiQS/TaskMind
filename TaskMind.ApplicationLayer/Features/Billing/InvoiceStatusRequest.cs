namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Carries the target status and reason for changing an invoice.</summary>
public sealed record InvoiceStatusRequest(string? Reason);
