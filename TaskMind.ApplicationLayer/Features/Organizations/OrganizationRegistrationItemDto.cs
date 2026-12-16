namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Carries organization registration item data returned by application operations.</summary>
public sealed record OrganizationRegistrationItemDto(
    Guid Id,
    string Name,
    string Field,
    string? TaxCode,
    string Email,
    string Phone,
    OrganizationAddressDto Address,
    string Status,
    DateTime JoinDate,
    Guid RequestedByUserId);
