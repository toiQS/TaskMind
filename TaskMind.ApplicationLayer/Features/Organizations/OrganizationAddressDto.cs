namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Carries organization address data returned by application operations.</summary>
public sealed record OrganizationAddressDto(string Street, string City, string Country);
