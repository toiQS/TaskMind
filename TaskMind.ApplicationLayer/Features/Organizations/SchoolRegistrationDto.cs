namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record SchoolRegistrationDto(
    string SchoolName,
    string Field,
    string Email,
    string Phone,
    OrganizationAddressDto? Address);
