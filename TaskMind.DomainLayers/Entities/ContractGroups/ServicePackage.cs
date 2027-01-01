using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ContractGroups
{
    #region service package
    /// <summary>
    /// Gói dịch vụ nền tảng: bộ điều khoản mẫu để soạn hợp đồng. Hợp đồng giữ bản sao điều khoản,
    /// nên sửa gói không làm thay đổi hợp đồng đã soạn.
    /// </summary>
    public class ServicePackage : EntityBase
    {
        private const string Denied = "Bạn không có quyền thực hiện thao tác này.";

        /// <summary>Tên gói; cần chỉ mục duy nhất.</summary>
        public string Name { get; private set; } = string.Empty;
        public string Description { get; private set; } = string.Empty;
        public decimal TransactionRatePercent { get; private set; }
        public decimal? FixedTransactionFee { get; private set; }
        public decimal CooperationFee { get; private set; }
        public decimal MonthlyMaintenanceFee { get; private set; }
        public decimal AdvertisingFee { get; private set; }
        public string SupportCommitment { get; private set; } = string.Empty;

        private ServicePackage() { }

        private static bool IsPlatform(Admin admin) => admin is { Status: EntityStatus.Active };

        /// <param name="existing">Các gói đã có, để kiểm tra trùng tên.</param>
        public static ServiceResult<ServicePackage> Create(Admin admin, string name, string? description,
            decimal transactionRatePercent, decimal? fixedTransactionFee, decimal cooperationFee,
            decimal monthlyMaintenanceFee, decimal advertisingFee, string supportCommitment,
            IEnumerable<ServicePackage> existing)
        {
            if (!IsPlatform(admin)) return ServiceResult<ServicePackage>.Forbidden(Denied);

            var package = new ServicePackage();
            var result = package.Apply(name, description, transactionRatePercent, fixedTransactionFee,
                cooperationFee, monthlyMaintenanceFee, advertisingFee, supportCommitment, existing);
            if (result.IsSuccess) return ServiceResult<ServicePackage>.Success(package);
            return result.IsConflict
                ? ServiceResult<ServicePackage>.Conflict(result.Message)
                : ServiceResult<ServicePackage>.Failure(result.Message);
        }

        public ServiceResult Update(Admin admin, string name, string? description,
            decimal transactionRatePercent, decimal? fixedTransactionFee, decimal cooperationFee,
            decimal monthlyMaintenanceFee, decimal advertisingFee, string supportCommitment,
            IEnumerable<ServicePackage> existing)
        {
            if (!IsPlatform(admin)) return ServiceResult.Forbidden(Denied);
            if (Status == EntityStatus.Deleted) return ServiceResult.Conflict("Gói dịch vụ đã bị xóa.");

            var result = Apply(name, description, transactionRatePercent, fixedTransactionFee,
                cooperationFee, monthlyMaintenanceFee, advertisingFee, supportCommitment, existing);
            if (result.IsSuccess) MarkUpdated();
            return result;
        }

        /// <summary>Ngừng cung cấp gói; hợp đồng đã soạn không bị ảnh hưởng.</summary>
        public ServiceResult Deactivate(Admin admin)
        {
            if (!IsPlatform(admin)) return ServiceResult.Forbidden(Denied);
            return Status == EntityStatus.Active
                ? UpdateStatus(EntityStatus.Blocked)
                : ServiceResult.Conflict("Gói dịch vụ không ở trạng thái đang cung cấp.");
        }

        public ServiceResult Activate(Admin admin)
        {
            if (!IsPlatform(admin)) return ServiceResult.Forbidden(Denied);
            return Status == EntityStatus.Blocked
                ? UpdateStatus(EntityStatus.Active)
                : ServiceResult.Conflict("Gói dịch vụ không ở trạng thái ngừng cung cấp.");
        }

        /// <summary>Soạn hợp đồng nền tảng theo điều khoản của gói.</summary>
        public ServiceResult<PlatformContract> DraftContract(Admin admin, Guid companyId, string number,
            DateTime effectiveUtc, DateTime? expiryUtc, string fileId)
        {
            if (!IsPlatform(admin)) return ServiceResult<PlatformContract>.Forbidden(Denied);
            if (Status != EntityStatus.Active)
                return ServiceResult<PlatformContract>.Conflict("Gói dịch vụ đã ngừng cung cấp.");

            var result = PlatformContracting.Draft(admin, companyId, number, TransactionRatePercent,
                CooperationFee, MonthlyMaintenanceFee, AdvertisingFee, SupportCommitment,
                effectiveUtc, expiryUtc, fileId, FixedTransactionFee);
            if (result.IsSuccess) result.Data!.ServicePackageId = Id;
            return result;
        }

        private ServiceResult Apply(string name, string? description, decimal transactionRatePercent,
            decimal? fixedTransactionFee, decimal cooperationFee, decimal monthlyMaintenanceFee,
            decimal advertisingFee, string supportCommitment, IEnumerable<ServicePackage> existing)
        {
            if (string.IsNullOrWhiteSpace(name)) return ServiceResult.Failure("Tên gói không được để trống.");
            var terms = PlatformContract.CheckTerms(transactionRatePercent, fixedTransactionFee,
                cooperationFee, monthlyMaintenanceFee, advertisingFee, supportCommitment);
            if (!terms.IsSuccess) return terms;

            var trimmed = name.Trim();
            if (existing.Any(p => p.Id != Id && p.Status != EntityStatus.Deleted &&
                    string.Equals(p.Name, trimmed, StringComparison.OrdinalIgnoreCase)))
                return ServiceResult.Conflict("Tên gói đã được sử dụng.");

            Name = trimmed;
            Description = description?.Trim() ?? string.Empty;
            TransactionRatePercent = transactionRatePercent;
            FixedTransactionFee = fixedTransactionFee;
            CooperationFee = cooperationFee;
            MonthlyMaintenanceFee = monthlyMaintenanceFee;
            AdvertisingFee = advertisingFee;
            SupportCommitment = supportCommitment.Trim();
            return ServiceResult.Success();
        }
    }
    #endregion
}