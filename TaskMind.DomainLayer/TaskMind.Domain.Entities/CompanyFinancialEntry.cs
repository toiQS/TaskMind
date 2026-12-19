using Microsoft.EntityFrameworkCore;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Cores;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.ObjectValues;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Result;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.DomainLayer.TaskMind.Domain.Entities;

[Index(nameof(CompanyId), nameof(EntryType), nameof(OccurredAtUtc))]
public sealed class CompanyFinancialEntry : AggregateRoot
{
    public Guid CompanyId { get; private set; }
    public FinancialEntryType EntryType { get; private set; }
    public string Category { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public Money Amount { get; private set; } = Money.Of(0);
    public DateTimeOffset OccurredAtUtc { get; private set; } = DateTimeOffset.UtcNow;

    private CompanyFinancialEntry() { }

    public static Result<CompanyFinancialEntry> Create(
        Guid companyId,
        FinancialEntryType entryType,
        string category,
        string description,
        decimal amount,
        string currency,
        DateTimeOffset? occurredAtUtc = null)
    {
        if (companyId == Guid.Empty)
            return Result<CompanyFinancialEntry>.Failure("CompanyId không hợp lệ.");
        if (!Enum.IsDefined(entryType))
            return Result<CompanyFinancialEntry>.Failure("Loại khoản tài chính không hợp lệ.");
        if (string.IsNullOrWhiteSpace(category) || category.Trim().Length > 100)
            return Result<CompanyFinancialEntry>.Failure("Danh mục tài chính không hợp lệ.");
        if (string.IsNullOrWhiteSpace(description) || description.Trim().Length > 2000)
            return Result<CompanyFinancialEntry>.Failure("Mô tả tài chính không hợp lệ.");
        if (amount <= 0)
            return Result<CompanyFinancialEntry>.Failure("Số tiền phải lớn hơn 0.");
        if (string.IsNullOrWhiteSpace(currency) || currency.Trim().Length != 3)
            return Result<CompanyFinancialEntry>.Failure("Mã tiền tệ không hợp lệ.");

        var entry = new CompanyFinancialEntry
        {
            CompanyId = companyId,
            EntryType = entryType,
            Category = category.Trim(),
            Description = description.Trim(),
            Amount = Money.Of(amount, currency.Trim().ToUpperInvariant()),
            OccurredAtUtc = occurredAtUtc ?? DateTimeOffset.UtcNow
        };
        entry.SetName(description.Trim());
        return Result<CompanyFinancialEntry>.Success(entry);
    }
}
