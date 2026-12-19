using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Models.Companies;

public sealed record CreateCompanyFinancialEntryRequest(
    FinancialEntryType EntryType,
    string Category,
    string Description,
    decimal Amount,
    string Currency,
    DateTimeOffset? OccurredAtUtc);
