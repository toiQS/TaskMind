namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Carries school registration data returned by application operations.</summary>
public sealed record SchoolRegistrationDto(
    string SchoolName,
    string Field,
    string Email,
    string Phone,
    OrganizationAddressDto? Address);
