namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Carries public organization data returned by application operations.</summary>
public sealed record PublicOrganizationDto(
    Guid Id,
    string Name,
    string Field,
    string Email,
    string Phone,
    OrganizationAddressDto Address,
    string MembershipPackage);
