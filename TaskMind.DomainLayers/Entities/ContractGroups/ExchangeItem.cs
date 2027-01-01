using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ContractGroups;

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
            if (result.IsSuccess) IsArbitrated = providerWins;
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
