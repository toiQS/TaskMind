namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Address fields used by the legacy organization update contract.</summary>
public sealed record OrganizationAddressDto(string Street, string City, string Province, string Country, string PostalCode);
