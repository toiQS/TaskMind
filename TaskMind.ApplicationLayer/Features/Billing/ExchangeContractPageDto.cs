namespace TaskMind.ApplicationLayer.Features.Billing;

public sealed record ExchangeContractPageDto(
    IReadOnlyCollection<ExchangeContractDto> Items, int Page, int PageSize, int TotalCount);
