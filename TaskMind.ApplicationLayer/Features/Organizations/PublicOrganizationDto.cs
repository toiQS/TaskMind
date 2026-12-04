namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record PublicOrganizationDto(
    Guid Id,
    string Name,
    string Field,
    string Email,
    string Phone,
    OrganizationAddressDto Address,
    string MembershipPackage);
