namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record OrganizationRegistrationPageDto(
    IReadOnlyList<OrganizationRegistrationItemDto> Items,
    int Page,
    int PageSize,
    int TotalCount);
