using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ContractGroups;

    /// <summary>Hợp đồng kinh tế giữa hai công ty.</summary>
    public class EconomicContract : Contract
    {
        public Guid CompanyAId { get; private set; }
        public Guid CompanyBId { get; private set; }
        /// <summary>Giá trị chỉ Owner hai bên xem được (qua GetValue). Cần cấu hình EF cho thuộc tính internal.</summary>
        internal decimal Value { get; private set; }

        public decimal? GetValue(Company company, Guid userId) => CanSeeValue(company, userId) ? Value : null;

        public decimal? GetItemValue(Company company, Guid userId, Guid itemId) =>
            CanSeeValue(company, userId) ? _items.FirstOrDefault(i => i.Id == itemId)?.Value : null;

        private bool CanSeeValue(Company company, Guid userId) =>
            company is not null && (company.Id == CompanyAId || company.Id == CompanyBId) &&
            company.HasRole(userId, CompanyType.Owner);

        /// <summary>Điều khoản bảo mật, áp dụng cả sau khi hợp đồng kết thúc.</summary>
        public string ConfidentialityClause { get; private set; } = string.Empty;
        public DateTime? ConfidentialUntilUtc { get; private set; }

        internal ServiceResult SetConfidentiality(string clause, DateTime untilUtc)
        {
            if (Progress != ContractStatus.Draft) return ServiceResult.Conflict("Chỉ sửa được khi còn nháp.");
            if (string.IsNullOrWhiteSpace(clause) || untilUtc <= (ExpiryDateUtc ?? EffectiveDateUtc))
                return ServiceResult.Failure("Điều khoản bảo mật phải kéo dài quá thời hạn hợp đồng.");
            ConfidentialityClause = clause.Trim();
            ConfidentialUntilUtc = untilUtc;
            MarkUpdated();
            return ServiceResult.Success();
        }

        internal override ServiceResult Submit() =>
            ConfidentialUntilUtc is null &&
            _items.Any(i => i.Kind is ExchangeKind.Project or ExchangeKind.Manpower)
                ? ServiceResult.Failure("Trao đổi dự án hoặc nhân lực phải có điều khoản bảo mật.")
                : base.Submit();

        private readonly List<ExchangeItem> _items = new();
        /// <summary>Các khoản trao đổi: nhân lực, dự án, công nghệ...</summary>
        public IReadOnlyCollection<ExchangeItem> Items => _items.AsReadOnly();

        private EconomicContract() { }

        /// <summary>Chỉ thêm khi còn nháp, để hai bên ký đúng nội dung đã xem.</summary>
        internal ServiceResult AddItem(ExchangeKind kind, Guid providerCompanyId, string description,
            decimal value, Guid? referenceId, DateTime dueAtUtc,
            ProjectDealType? projectDeal = null, DateTime? licenseEndsAtUtc = null)
        {
            if (Progress != ContractStatus.Draft) return ServiceResult.Conflict("Chỉ thêm được khi còn nháp.");
            if (!Enum.IsDefined(kind) || (providerCompanyId != CompanyAId && providerCompanyId != CompanyBId) ||
                string.IsNullOrWhiteSpace(description) || value < 0 || dueAtUtc <= EffectiveDateUtc)
                return ServiceResult.Failure("Khoản trao đổi không hợp lệ.");
            if (kind == ExchangeKind.Project
                    ? referenceId is null || projectDeal is not { } deal || !Enum.IsDefined(deal)
                    : projectDeal is not null)
                return ServiceResult.Failure("Khoản dự án phải chỉ rõ dự án và hình thức trao đổi.");
            if (kind == ExchangeKind.Manpower && referenceId is null)
                return ServiceResult.Failure("Khoản nhân lực phải chỉ rõ nhân sự.");
            if (projectDeal == ProjectDealType.UsageLicense
                    ? licenseEndsAtUtc is null || licenseEndsAtUtc <= dueAtUtc
                    : licenseEndsAtUtc is not null)
                return ServiceResult.Failure("Chỉ quyền sử dụng mới có thời hạn thuê, và phải sau hạn giao.");
            var item = ExchangeItem.Create(Id, kind, providerCompanyId, description.Trim(), value,
                referenceId, dueAtUtc);
            item.SetProjectDeal(projectDeal, licenseEndsAtUtc);
            _items.Add(item);
            MarkUpdated();
            return ServiceResult.Success();
        }

        internal static ServiceResult<EconomicContract> Create(Guid companyAId, Guid companyBId, string number,
            string title, decimal value, DateTime effectiveUtc, DateTime? expiryUtc, string fileId)
        {
            if (companyBId == Guid.Empty || companyAId == companyBId || value < 0)
                return ServiceResult<EconomicContract>.Failure("Hai bên hoặc giá trị hợp đồng không hợp lệ.");
            var contract = new EconomicContract { CompanyAId = companyAId, CompanyBId = companyBId, Value = value };
            var result = contract.Initialize(number, title, effectiveUtc, expiryUtc, fileId);
            return result.IsSuccess
                ? ServiceResult<EconomicContract>.Success(contract)
                : ServiceResult<EconomicContract>.Failure(result.Message);
        }
    }
