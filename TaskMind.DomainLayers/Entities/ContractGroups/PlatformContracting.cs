using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ContractGroups;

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
