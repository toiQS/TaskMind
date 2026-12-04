namespace TaskMind.ApplicationLayer.Features.Organizations;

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
