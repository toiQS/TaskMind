using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.CompanyGroups;

public sealed class CompanyFinancialEntry : EntityBase
{
    public Guid CompanyId { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public string Label { get; private set; } = string.Empty;
    public string Category { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public DateOnly Date { get; private set; }
    public CompanyFinancialEntryType Type { get; private set; }

    private CompanyFinancialEntry() { }

    public static ServiceResult<CompanyFinancialEntry> Create(
        Guid companyId,
        Guid createdByUserId,
        string label,
        string category,
        decimal amount,
        DateOnly date,
        CompanyFinancialEntryType type)
    {
        if (companyId == Guid.Empty || createdByUserId == Guid.Empty)
            return ServiceResult<CompanyFinancialEntry>.Failure("Công ty hoặc người tạo không hợp lệ.");
        if (string.IsNullOrWhiteSpace(label) || label.Trim().Length > 200)
            return ServiceResult<CompanyFinancialEntry>.Failure("Tên khoản mục bắt buộc và tối đa 200 ký tự.");
        if (string.IsNullOrWhiteSpace(category) || category.Trim().Length > 100)
            return ServiceResult<CompanyFinancialEntry>.Failure("Danh mục bắt buộc và tối đa 100 ký tự.");
        if (amount <= 0)
            return ServiceResult<CompanyFinancialEntry>.Failure("Số tiền phải lớn hơn 0.");
        if (!Enum.IsDefined(type))
            return ServiceResult<CompanyFinancialEntry>.Failure("Loại khoản mục không hợp lệ.");

        return ServiceResult<CompanyFinancialEntry>.Success(new CompanyFinancialEntry
        {
            CompanyId = companyId,
            CreatedByUserId = createdByUserId,
            Label = label.Trim(),
            Category = category.Trim(),
            Amount = amount,
            Date = date,
            Type = type
        });
    }
}
