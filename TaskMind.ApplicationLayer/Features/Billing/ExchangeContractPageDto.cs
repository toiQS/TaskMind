namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Represents a paginated result containing exchange contract records.</summary>
public sealed record ExchangeContractPageDto(
    IReadOnlyCollection<ExchangeContractDto> Items, int Page, int PageSize, int TotalCount);
