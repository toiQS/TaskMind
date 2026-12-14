namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Carries organization update data returned by application operations.</summary>
public sealed record OrganizationUpdateDto(
    string Name,
    string Field,
    string Email,
    string Phone,
    OrganizationAddressDto? Address);
