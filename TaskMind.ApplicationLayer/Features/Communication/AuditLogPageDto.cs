namespace TaskMind.ApplicationLayer.Features.Communication;

public sealed record AuditLogPageDto(
    IReadOnlyCollection<AuditLogItemDto> Items,
    int Page,
    int PageSize,
    int TotalCount);
