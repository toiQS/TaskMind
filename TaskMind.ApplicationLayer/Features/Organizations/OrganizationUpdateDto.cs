namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record OrganizationUpdateDto(
    string Name,
    string Field,
    string Email,
    string Phone,
    OrganizationAddressDto? Address);
