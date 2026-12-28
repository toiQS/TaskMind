using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities
{
    #region contract
    /// <summary>Phần chung của hợp đồng. Bên A luôn là công ty lập hợp đồng.</summary>
    public abstract class Contract : EntityBase
    {
        public string ContractNumber { get; private set; } = string.Empty;
        public string Title { get; private set; } = string.Empty;
        public DateTime EffectiveDateUtc { get; private set; }
        /// <summary>null là không xác định thời hạn.</summary>
        public DateTime? ExpiryDateUtc { get; private set; }
        /// <summary>Tệp hợp đồng trên kho lưu trữ.</summary>
        public string FileId { get; private set; } = string.Empty;
        public ContractStatus Progress { get; private set; }
        public Guid? SignedByAUserId { get; private set; }
        public DateTime? SignedByAAtUtc { get; private set; }
        public Guid? SignedByBUserId { get; private set; }
        public DateTime? SignedByBAtUtc { get; private set; }
        public DateTime? TerminatedAtUtc { get; private set; }
        public string? TerminationReason { get; private set; }

        protected Contract() { }

        protected ServiceResult Initialize(string number, string title, DateTime effectiveUtc,
            DateTime? expiryUtc, string fileId)
        {
            if (string.IsNullOrWhiteSpace(number) || string.IsNullOrWhiteSpace(title) ||
                string.IsNullOrWhiteSpace(fileId))
                return ServiceResult.Failure("Số hợp đồng, tiêu đề và tệp đính kèm không được để trống.");
            if (expiryUtc <= effectiveUtc)
                return ServiceResult.Failure("Ngày hết hạn phải sau ngày hiệu lực.");
            ContractNumber = number.Trim();
            Title = title.Trim();
            EffectiveDateUtc = effectiveUtc;
            ExpiryDateUtc = expiryUtc;
            FileId = fileId;
            return ServiceResult.Success();
        }

        /// <summary>Ngày kết thúc thực tế (chấm dứt sớm hoặc hết hạn).</summary>
        public DateTime? EndedAt(DateTime nowUtc) =>
            TerminatedAtUtc ?? (ExpiryDateUtc <= nowUtc ? ExpiryDateUtc : null);

        /// <summary>Đã ký đủ và đang trong thời gian hiệu lực.</summary>
        public bool IsInForce(DateTime nowUtc) =>
            Progress == ContractStatus.Active && EffectiveDateUtc <= nowUtc &&
            (ExpiryDateUtc is null || nowUtc < ExpiryDateUtc);

        /// <summary>Mốc nhắc gần nhất đã gửi (30 hoặc 7 ngày).</summary>
        public int? LastReminderDays { get; private set; }

        public int? DueReminder(DateTime nowUtc) => Progress == ContractStatus.Active
            ? ExpiryReminder.Due(ExpiryDateUtc, LastReminderDays, nowUtc) : null;

        /// <summary>Gọi sau khi gửi thông báo thành công.</summary>
        public void MarkReminded(int days) { LastReminderDays = days; MarkUpdated(); }

        internal virtual ServiceResult Submit() => Move(Progress == ContractStatus.Draft, ContractStatus.PendingSignature);

        internal ServiceResult Cancel() => Move(
            Progress is ContractStatus.Draft or ContractStatus.PendingSignature, ContractStatus.Cancelled);

        internal ServiceResult Sign(ContractSide side, Guid userId, DateTime nowUtc)
        {
            if (Progress != ContractStatus.PendingSignature)
                return ServiceResult.Conflict("Hợp đồng không chờ ký.");
            if ((side == ContractSide.A ? SignedByAUserId : SignedByBUserId) is not null)
                return ServiceResult.Conflict("Bên này đã ký.");

            if (side == ContractSide.A) { SignedByAUserId = userId; SignedByAAtUtc = nowUtc; }
            else { SignedByBUserId = userId; SignedByBAtUtc = nowUtc; }

            if (SignedByAUserId is not null && SignedByBUserId is not null)
                Progress = ContractStatus.Active;
            MarkUpdated();
            return ServiceResult.Success("Ký hợp đồng thành công.");
        }

        internal ServiceResult Terminate(string reason, DateTime nowUtc)
        {
            if (Progress != ContractStatus.Active) return ServiceResult.Conflict("Hợp đồng không còn hiệu lực.");
            if (string.IsNullOrWhiteSpace(reason)) return ServiceResult.Failure("Phải nêu lý do chấm dứt.");
            TerminationReason = reason.Trim();
            TerminatedAtUtc = nowUtc;
            return Move(true, ContractStatus.Terminated);
        }

        /// <summary>Tác vụ nền gọi để đánh dấu hết hạn.</summary>
        public ServiceResult Expire(DateTime nowUtc) => Move(
            Progress == ContractStatus.Active && ExpiryDateUtc <= nowUtc, ContractStatus.Expired);

        private ServiceResult Move(bool allowed, ContractStatus to)
        {
            if (!allowed) return ServiceResult.Conflict("Trạng thái hợp đồng không phù hợp.");
            Progress = to;
            MarkUpdated();
            return ServiceResult.Success();
        }
    }

    /// <summary>Hợp đồng lao động: công ty (A) và người dùng (B).</summary>
    public class LaborContract : Contract
    {
        public Guid CompanyId { get; private set; }
        public Guid UserId { get; private set; }
        public Guid? ApplicationId { get; private set; }
        public string Position { get; private set; } = string.Empty;
        public string JobDescription { get; private set; } = string.Empty;
        public string WorkingSchedule { get; private set; } = string.Empty;
        public decimal Salary { get; private set; }

        private LaborContract() { }

        internal static ServiceResult<LaborContract> Create(Guid companyId, Guid userId, Guid? applicationId,
            string number, string position, string jobDescription, string workingSchedule, decimal salary,
            DateTime effectiveUtc, DateTime? expiryUtc, string fileId)
        {
            if (userId == Guid.Empty || string.IsNullOrWhiteSpace(position) ||
                string.IsNullOrWhiteSpace(jobDescription) || string.IsNullOrWhiteSpace(workingSchedule) || salary < 0)
                return ServiceResult<LaborContract>.Failure("Thông tin hợp đồng lao động không hợp lệ.");

            var contract = new LaborContract
            {
                CompanyId = companyId,
                UserId = userId,
                ApplicationId = applicationId,
                Position = position.Trim(),
                JobDescription = jobDescription.Trim(),
                WorkingSchedule = workingSchedule.Trim(),
                Salary = salary
            };
            var result = contract.Initialize(number, $"Hợp đồng lao động - {position.Trim()}",
                effectiveUtc, expiryUtc, fileId);
            return result.IsSuccess
                ? ServiceResult<LaborContract>.Success(contract)
                : ServiceResult<LaborContract>.Failure(result.Message);
        }
    }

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

    public class ExchangeItem : EntityBase
    {
        public Guid ContractId { get; private set; }
        public ExchangeKind Kind { get; private set; }
        public Guid ProviderCompanyId { get; private set; }
        public string Description { get; private set; } = string.Empty;
        internal decimal Value { get; private set; }
        /// <summary>UserId (nhân lực) hoặc CompanyProjectId (dự án), nếu có.</summary>
        public Guid? ReferenceId { get; private set; }
        public DateTime DueAtUtc { get; private set; }
        public ExchangeStatus Progress { get; private set; }
        public ProjectDealType? ProjectDeal { get; private set; }
        public DateTime? LicenseEndsAtUtc { get; private set; }

        private ExchangeItem() { }

        internal void SetProjectDeal(ProjectDealType? deal, DateTime? licenseEndsAtUtc)
        {
            ProjectDeal = deal;
            LicenseEndsAtUtc = licenseEndsAtUtc;
        }

        internal static ExchangeItem Create(Guid contractId, ExchangeKind kind, Guid providerCompanyId,
            string description, decimal value, Guid? referenceId, DateTime dueAtUtc) =>
            new()
            {
                ContractId = contractId,
                Kind = kind,
                ProviderCompanyId = providerCompanyId,
                Description = description,
                Value = value,
                ReferenceId = referenceId,
                DueAtUtc = dueAtUtc
            };

        public string? RejectionReason { get; private set; }
        /// <summary>Admin nền tảng đã xử bên cung cấp đúng: bên nhận không từ chối lại được.</summary>
        public bool IsArbitrated { get; private set; }

        internal ServiceResult Reject(string reason)
        {
            if (IsArbitrated || string.IsNullOrWhiteSpace(reason))
                return ServiceResult.Failure("Đã phân xử hoặc thiếu lý do từ chối.");
            var result = Move(ExchangeStatus.Delivered, ExchangeStatus.Rejected);
            if (result.IsSuccess) RejectionReason = reason.Trim();
            return result;
        }

        internal ServiceResult Resolve(bool providerWins)
        {
            // Dự án vẫn phải qua ProjectExchange.Accept để thực sự chuyển giao
            var to = !providerWins ? ExchangeStatus.Rejected
                : Kind == ExchangeKind.Project ? ExchangeStatus.Delivered : ExchangeStatus.Confirmed;
            var result = Move(ExchangeStatus.Disputed, to);
            if (result.IsSuccess) IsArbitrated = true;
            return result;
        }

        internal ServiceResult Move(ExchangeStatus from, ExchangeStatus to)
        {
            if (Progress != from) return ServiceResult.Conflict("Trạng thái khoản trao đổi không phù hợp.");
            Progress = to;
            MarkUpdated();
            return ServiceResult.Success();
        }
    }

    /// <summary>Hợp đồng hợp tác giữa hai công ty: cho phép gửi yêu cầu hỗ trợ.</summary>
    public class CooperationContract : Contract
    {
        public Guid CompanyAId { get; private set; }
        public Guid CompanyBId { get; private set; }
        public string Scope { get; private set; } = string.Empty;

        private CooperationContract() { }

        internal static ServiceResult<CooperationContract> Create(Guid companyAId, Guid companyBId,
            string number, string title, string scope, DateTime effectiveUtc, DateTime? expiryUtc, string fileId)
        {
            if (companyBId == Guid.Empty || companyAId == companyBId || string.IsNullOrWhiteSpace(scope))
                return ServiceResult<CooperationContract>.Failure("Đối tác hoặc phạm vi hợp tác không hợp lệ.");
            var contract = new CooperationContract
            { CompanyAId = companyAId, CompanyBId = companyBId, Scope = scope.Trim() };
            var result = contract.Initialize(number, title, effectiveUtc, expiryUtc, fileId);
            return result.IsSuccess
                ? ServiceResult<CooperationContract>.Success(contract)
                : ServiceResult<CooperationContract>.Failure(result.Message);
        }
    }

    /// <summary>Hợp đồng giữa nền tảng (A) và doanh nghiệp (B).</summary>
    public class PlatformContract : Contract
    {
        public Guid CompanyId { get; private set; }
        public decimal TransactionRatePercent { get; private set; }
        /// <summary>Phí cố định mỗi giao dịch; khác null thì nền tảng không cần biết giá trị.</summary>
        public decimal? FixedTransactionFee { get; private set; }
        public decimal CooperationFee { get; private set; }
        public decimal MonthlyMaintenanceFee { get; private set; }
        public decimal AdvertisingFee { get; private set; }
        /// <summary>Hỗ trợ và tính năng nền tảng cam kết.</summary>
        public string SupportCommitment { get; private set; } = string.Empty;

        /// <summary>Gói dịch vụ dùng để soạn; null nếu điều khoản được thỏa thuận riêng.</summary>
        public Guid? ServicePackageId { get; internal set; }

        private PlatformContract() { }

        internal static ServiceResult CheckTerms(decimal transactionRatePercent, decimal? fixedTransactionFee,
            decimal cooperationFee, decimal monthlyMaintenanceFee, decimal advertisingFee,
            string supportCommitment)
        {
            if (fixedTransactionFee < 0 || (fixedTransactionFee is not null && transactionRatePercent != 0))
                return ServiceResult.Failure("Chỉ chọn một: phí phần trăm hoặc phí cố định.");
            if (transactionRatePercent is < 0 or > 100 || cooperationFee < 0 || monthlyMaintenanceFee < 0 ||
                advertisingFee < 0 || string.IsNullOrWhiteSpace(supportCommitment))
                return ServiceResult.Failure("Điều khoản phí hoặc hỗ trợ không hợp lệ.");
            return ServiceResult.Success();
        }

        internal static ServiceResult<PlatformContract> Create(Guid companyId, string number,
            decimal transactionRatePercent, decimal cooperationFee, decimal monthlyMaintenanceFee,
            decimal advertisingFee, string supportCommitment, DateTime effectiveUtc, DateTime? expiryUtc,
            string fileId, decimal? fixedTransactionFee)
        {
            var terms = CheckTerms(transactionRatePercent, fixedTransactionFee, cooperationFee,
                monthlyMaintenanceFee, advertisingFee, supportCommitment);
            if (companyId == Guid.Empty || !terms.IsSuccess)
                return ServiceResult<PlatformContract>.Failure(
                    terms.IsSuccess ? "Doanh nghiệp không hợp lệ." : terms.Message);
            var contract = new PlatformContract
            {
                CompanyId = companyId,
                TransactionRatePercent = transactionRatePercent,
                FixedTransactionFee = fixedTransactionFee,
                CooperationFee = cooperationFee,
                MonthlyMaintenanceFee = monthlyMaintenanceFee,
                AdvertisingFee = advertisingFee,
                SupportCommitment = supportCommitment.Trim()
            };
            var result = contract.Initialize(number, "Hợp đồng dịch vụ nền tảng", effectiveUtc, expiryUtc, fileId);
            return result.IsSuccess
                ? ServiceResult<PlatformContract>.Success(contract)
                : ServiceResult<PlatformContract>.Failure(result.Message);
        }
    }

    /// <summary>Hợp đồng đối tác: công ty (A) và cơ sở đào tạo (B).</summary>
    public class PartnershipContract : Contract
    {
        public Guid CompanyId { get; private set; }
        public Guid SchoolId { get; private set; }
        public string Scope { get; private set; } = string.Empty;

        private PartnershipContract() { }

        internal static ServiceResult<PartnershipContract> Create(Guid companyId, Guid schoolId, string number,
            string title, string scope, DateTime effectiveUtc, DateTime? expiryUtc, string fileId)
        {
            if (schoolId == Guid.Empty || string.IsNullOrWhiteSpace(scope))
                return ServiceResult<PartnershipContract>.Failure("Trường hoặc phạm vi hợp tác không hợp lệ.");
            var contract = new PartnershipContract
            { CompanyId = companyId, SchoolId = schoolId, Scope = scope.Trim() };
            var result = contract.Initialize(number, title, effectiveUtc, expiryUtc, fileId);
            return result.IsSuccess
                ? ServiceResult<PartnershipContract>.Success(contract)
                : ServiceResult<PartnershipContract>.Failure(result.Message);
        }
    }
    #endregion

    #region platform contracting
    /// <summary>Phía nền tảng: chỉ quản trị viên soạn và ký. Doanh nghiệp ký bằng SignAsCompanyB.</summary>
    public static class PlatformContracting
    {
        private const string Denied = "Bạn không có quyền thực hiện thao tác này.";

        private static bool IsPlatform(Admin admin) => admin is { Status: EntityStatus.Active };

        public static ServiceResult<PlatformContract> Draft(Admin admin, Guid companyId, string number,
            decimal transactionRatePercent, decimal cooperationFee, decimal monthlyMaintenanceFee,
            decimal advertisingFee, string supportCommitment, DateTime effectiveUtc, DateTime? expiryUtc,
            string fileId, decimal? fixedTransactionFee = null) =>
            IsPlatform(admin)
                ? PlatformContract.Create(companyId, number, transactionRatePercent, cooperationFee,
                    monthlyMaintenanceFee, advertisingFee, supportCommitment, effectiveUtc, expiryUtc, fileId,
                    fixedTransactionFee)
                : ServiceResult<PlatformContract>.Forbidden(Denied);

        public static ServiceResult Submit(PlatformContract contract, Admin admin) =>
            contract is not null && IsPlatform(admin) ? contract.Submit() : ServiceResult.Forbidden(Denied);

        public static ServiceResult Sign(PlatformContract contract, Admin admin, DateTime nowUtc) =>
            contract is not null && IsPlatform(admin)
                ? contract.Sign(ContractSide.A, admin.Id, nowUtc)
                : ServiceResult.Forbidden(Denied);

        public static ServiceResult Cancel(PlatformContract contract, Admin admin) =>
            contract is not null && IsPlatform(admin) ? contract.Cancel() : ServiceResult.Forbidden(Denied);

        public static ServiceResult Terminate(PlatformContract contract, Admin admin, string reason,
            DateTime nowUtc) =>
            contract is not null && IsPlatform(admin)
                ? contract.Terminate(reason, nowUtc)
                : ServiceResult.Forbidden(Denied);
    }
    #endregion

    #region contracting service
    /// <summary>Phân quyền hợp đồng: HR được soạn HĐ lao động; chỉ Owner ký thay công ty.</summary>
    public static class Contracting
    {
        private const string Denied = "Bạn không có quyền thực hiện thao tác này.";

        private static bool IsOwner(Company? company, Guid userId) =>
            company is not null && company.HasRole(userId, CompanyType.Owner);

        private static bool CanDraftLabor(Company? company, Guid userId) =>
            company is not null && company.HasRole(userId, CompanyType.Owner, CompanyType.Admin, CompanyType.HR);

        public static ServiceResult<LaborContract> DraftLabor(Company company, Guid actorUserId, Guid userId,
            Guid? applicationId, string number, string position, string jobDescription, string workingSchedule,
            decimal salary, DateTime effectiveUtc, DateTime? expiryUtc, string fileId) =>
            CanDraftLabor(company, actorUserId)
                ? LaborContract.Create(company.Id, userId, applicationId, number, position, jobDescription,
                    workingSchedule, salary, effectiveUtc, expiryUtc, fileId)
                : ServiceResult<LaborContract>.Forbidden(Denied);

        public static ServiceResult<EconomicContract> DraftEconomic(Company companyA, Guid actorUserId,
            Guid companyBId, string number, string title, decimal value, DateTime effectiveUtc,
            DateTime? expiryUtc, string fileId) =>
            IsOwner(companyA, actorUserId)
                ? EconomicContract.Create(companyA.Id, companyBId, number, title, value,
                    effectiveUtc, expiryUtc, fileId)
                : ServiceResult<EconomicContract>.Forbidden(Denied);

        public static ServiceResult<PartnershipContract> DraftPartnership(Company company, Guid actorUserId,
            Guid schoolId, string number, string title, string scope, DateTime effectiveUtc,
            DateTime? expiryUtc, string fileId) =>
            IsOwner(company, actorUserId)
                ? PartnershipContract.Create(company.Id, schoolId, number, title, scope,
                    effectiveUtc, expiryUtc, fileId)
                : ServiceResult<PartnershipContract>.Forbidden(Denied);

        /// <summary>Công ty bên A gửi hợp đồng đi ký.</summary>
        public static ServiceResult Submit(Contract contract, Company companyA, Guid actorUserId) =>
            IsPartyA(contract, companyA, actorUserId) ? contract.Submit() : ServiceResult.Forbidden(Denied);

        public static ServiceResult Cancel(Contract contract, Company companyA, Guid actorUserId) =>
            IsPartyA(contract, companyA, actorUserId) ? contract.Cancel() : ServiceResult.Forbidden(Denied);

        public static ServiceResult SignAsCompanyA(Contract contract, Company companyA, Guid ownerUserId,
            DateTime nowUtc) =>
            IsOwner(companyA, ownerUserId) && PartyA(contract) == companyA.Id
                ? contract.Sign(ContractSide.A, ownerUserId, nowUtc)
                : ServiceResult.Forbidden(Denied);

        public static ServiceResult SignAsEmployee(LaborContract contract, User user, DateTime nowUtc) =>
            contract is not null && user is { Status: EntityStatus.Active } && contract.UserId == user.Id
                ? contract.Sign(ContractSide.B, user.Id, nowUtc)
                : ServiceResult.Forbidden(Denied);

        public static ServiceResult<CooperationContract> DraftCooperation(Company companyA, Guid actorUserId,
            Guid companyBId, string number, string title, string scope, DateTime effectiveUtc,
            DateTime? expiryUtc, string fileId) =>
            IsOwner(companyA, actorUserId)
                ? CooperationContract.Create(companyA.Id, companyBId, number, title, scope,
                    effectiveUtc, expiryUtc, fileId)
                : ServiceResult<CooperationContract>.Forbidden(Denied);

        public static ServiceResult AddExchangeItem(EconomicContract contract, Company companyA, Guid actorUserId,
            ExchangeKind kind, Guid providerCompanyId, string description, decimal value, Guid? referenceId,
            DateTime dueAtUtc, ProjectDealType? projectDeal = null, DateTime? licenseEndsAtUtc = null) =>
            contract is not null && IsOwner(companyA, actorUserId) && contract.CompanyAId == companyA.Id
                ? contract.AddItem(kind, providerCompanyId, description, value, referenceId, dueAtUtc,
                    projectDeal, licenseEndsAtUtc)
                : ServiceResult.Forbidden(Denied);

        /// <summary>Bên cung cấp báo đã giao.</summary>
        public static ServiceResult DeliverItem(EconomicContract contract, Company provider, Guid actorUserId,
            Guid itemId, DateTime nowUtc)
        {
            var item = contract?.Items.FirstOrDefault(i => i.Id == itemId);
            if (item is null || !IsOwner(provider, actorUserId) || item.ProviderCompanyId != provider.Id)
                return ServiceResult.Forbidden(Denied);
            return contract!.IsInForce(nowUtc)
                ? item.Move(item.Progress == ExchangeStatus.Rejected
                    ? ExchangeStatus.Rejected : ExchangeStatus.Pending, ExchangeStatus.Delivered)
                : ServiceResult.Conflict("Hợp đồng không còn hiệu lực.");
        }

        /// <summary>Bên nhận xác nhận, được phép sau khi hợp đồng kết thúc.</summary>
        public static ServiceResult ConfirmItem(EconomicContract contract, Company receiver, Guid actorUserId,
            Guid itemId)
        {
            var item = contract?.Items.FirstOrDefault(i => i.Id == itemId);
            if (item is null || !IsOwner(receiver, actorUserId) || item.ProviderCompanyId == receiver.Id ||
                (receiver.Id != contract!.CompanyAId && receiver.Id != contract.CompanyBId))
                return ServiceResult.Forbidden(Denied);
            if (item.Kind == ExchangeKind.Project)
                return ServiceResult.Conflict("Khoản dự án được nhận qua ProjectExchange.Accept.");
            return item.Move(ExchangeStatus.Delivered, ExchangeStatus.Confirmed);
        }

        public static ServiceResult SetConfidentiality(EconomicContract contract, Company companyA,
            Guid actorUserId, string clause, DateTime untilUtc) =>
            contract is not null && IsOwner(companyA, actorUserId) && contract.CompanyAId == companyA.Id
                ? contract.SetConfidentiality(clause, untilUtc)
                : ServiceResult.Forbidden(Denied);

        public static ServiceResult RejectItem(EconomicContract contract, Company receiver, Guid actorUserId,
            Guid itemId, string reason)
        {
            var item = contract?.Items.FirstOrDefault(i => i.Id == itemId);
            return item is not null && IsOwner(receiver, actorUserId) && item.ProviderCompanyId != receiver.Id &&
                   (receiver.Id == contract!.CompanyAId || receiver.Id == contract.CompanyBId)
                ? item.Reject(reason)
                : ServiceResult.Forbidden(Denied);
        }

        /// <summary>Bên cung cấp không đồng ý việc bị từ chối, chuyển admin nền tảng phân xử.</summary>
        public static ServiceResult DisputeItem(EconomicContract contract, Company provider, Guid actorUserId,
            Guid itemId)
        {
            var item = contract?.Items.FirstOrDefault(i => i.Id == itemId);
            if (item is null || !IsOwner(provider, actorUserId) || item.ProviderCompanyId != provider.Id ||
                item.IsArbitrated)
                return ServiceResult.Forbidden(Denied);
            return item.Move(ExchangeStatus.Rejected, ExchangeStatus.Disputed);
        }

        public static ServiceResult ResolveDispute(EconomicContract contract, Admin admin, Guid itemId,
            bool providerWins)
        {
            var item = contract?.Items.FirstOrDefault(i => i.Id == itemId);
            return item is not null && admin is { Status: EntityStatus.Active }
                ? item.Resolve(providerWins)
                : ServiceResult.Forbidden(Denied);
        }

        public static ServiceResult SignAsCompanyB(Contract contract, Company companyB, Guid ownerUserId,
            DateTime nowUtc) =>
            IsOwner(companyB, ownerUserId) && PartnerB(contract) == companyB.Id
                ? contract.Sign(ContractSide.B, ownerUserId, nowUtc)
                : ServiceResult.Forbidden(Denied);

        public static ServiceResult TerminateAsCompanyB(Contract contract, Company companyB, Guid ownerUserId,
            string reason, DateTime nowUtc) =>
            IsOwner(companyB, ownerUserId) && PartnerB(contract) == companyB.Id
                ? contract.Terminate(reason, nowUtc)
                : ServiceResult.Forbidden(Denied);

        private static Guid? PartnerB(Contract contract) => contract switch
        {
            EconomicContract c => c.CompanyBId,
            CooperationContract c => c.CompanyBId,
            PlatformContract c => c.CompanyId,
            _ => null
        };

        public static ServiceResult SignAsSchool(PartnershipContract contract, School school, Guid userId,
            DateTime nowUtc) =>
            contract is not null && school is not null && contract.SchoolId == school.Id &&
            school.IsSchoolAdmin(userId)
                ? contract.Sign(ContractSide.B, userId, nowUtc)
                : ServiceResult.Forbidden(Denied);

        public static ServiceResult TerminateAsSchool(PartnershipContract contract, School school, Guid userId,
            string reason, DateTime nowUtc) =>
            contract is not null && school is not null && contract.SchoolId == school.Id &&
            school.IsSchoolAdmin(userId)
                ? contract.Terminate(reason, nowUtc)
                : ServiceResult.Forbidden(Denied);

        /// <summary>Chấm dứt từ phía công ty A.</summary>
        public static ServiceResult Terminate(Contract contract, Company companyA, Guid ownerUserId,
            string reason, DateTime nowUtc) =>
            IsOwner(companyA, ownerUserId) && PartyA(contract) == companyA.Id
                ? contract.Terminate(reason, nowUtc)
                : ServiceResult.Forbidden(Denied);

        private static bool IsPartyA(Contract contract, Company company, Guid userId) =>
            company is not null && PartyA(contract) == company.Id &&
            (contract is LaborContract ? CanDraftLabor(company, userId) : IsOwner(company, userId));

        private static Guid? PartyA(Contract contract) => contract switch
        {
            LaborContract c => c.CompanyId,
            EconomicContract c => c.CompanyAId,
            CooperationContract c => c.CompanyAId,
            PartnershipContract c => c.CompanyId,
            _ => null
        };
    }
    #endregion
}