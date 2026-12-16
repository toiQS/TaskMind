namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Contains a page of audit entries and the page's total count.</summary>
public sealed record AuditLogPageDto(
    IReadOnlyCollection<AuditLogItemDto> Items,
    int Page,
    int PageSize,
    int TotalCount);
