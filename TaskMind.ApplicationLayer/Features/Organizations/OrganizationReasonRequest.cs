namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Carries a reason accompanying an organization action.</summary>
public sealed record OrganizationReasonRequest(string? Reason);
