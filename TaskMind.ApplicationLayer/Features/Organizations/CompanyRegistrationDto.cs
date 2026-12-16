namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Carries company registration data returned by application operations.</summary>
public sealed record CompanyRegistrationDto(
    string CompanyName,
    string TaxCode,
    string Field,
    string Email,
    string Phone,
    OrganizationAddressDto? Address);
