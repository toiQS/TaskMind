namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a paginated result containing organization registration records.</summary>
public sealed record OrganizationRegistrationPageDto(
    IReadOnlyList<OrganizationRegistrationItemDto> Items,
    int Page,
    int PageSize,
    int TotalCount);
