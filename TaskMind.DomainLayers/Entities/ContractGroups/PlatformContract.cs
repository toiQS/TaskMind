using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ContractGroups;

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
