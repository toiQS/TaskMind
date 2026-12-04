namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record CompanyRegistrationDto(
    string CompanyName,
    string TaxCode,
    string Field,
    string Email,
    string Phone,
    OrganizationAddressDto? Address);
