using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.ContractGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ProjectGroups
{
    #region project license
    /// <summary>Quyền sử dụng thương mại (thuê): không chuyển sở hữu, không cấp mã nguồn.</summary>
    public class ProjectLicense : EntityBase
    {
        public Guid ContractId { get; private set; }
        public Guid CompanyProjectId { get; private set; }
        public Guid LicenseeCompanyId { get; private set; }
        public DateTime StartsAtUtc { get; private set; }
        public DateTime EndsAtUtc { get; private set; }

        private ProjectLicense() { }

        internal static ProjectLicense Create(Guid contractId, Guid companyProjectId, Guid licenseeId,
            DateTime startsAtUtc, DateTime endsAtUtc) =>
            new()
            {
                ContractId = contractId,
                CompanyProjectId = companyProjectId,
                LicenseeCompanyId = licenseeId,
                StartsAtUtc = startsAtUtc,
                EndsAtUtc = endsAtUtc
            };

        public int? LastReminderDays { get; private set; }
        public int? DueReminder(DateTime nowUtc) => ExpiryReminder.Due(EndsAtUtc, LastReminderDays, nowUtc);
        public void MarkReminded(int days) { LastReminderDays = days; MarkUpdated(); }

        /// <summary>Hợp đồng bị chấm dứt thì quyền sử dụng cũng hết.</summary>
        public bool IsValid(EconomicContract contract, DateTime nowUtc) =>
            contract?.Id == ContractId && contract.Progress != ContractStatus.Terminated &&
            StartsAtUtc <= nowUtc && nowUtc < EndsAtUtc;
    }
    #endregion

    /// <summary>Nhắc trước 30 và 7 ngày; tác vụ nền ở tầng service gọi và gửi thông báo.</summary>
    public static class ExpiryReminder
    {
        public static int? Due(DateTime? expiryUtc, int? lastSentDays, DateTime nowUtc)
        {
            if (expiryUtc is not { } expiry || expiry <= nowUtc) return null;
            var left = expiry - nowUtc;
            if (left <= TimeSpan.FromDays(7)) return lastSentDays == 7 ? null : 7;
            return left <= TimeSpan.FromDays(30) && lastSentDays is null ? 30 : null;
        }
    }

    #region project exchange
    public static class ProjectExchange
    {
        private const string Denied = "Bạn không có quyền thực hiện thao tác này.";

        /// <summary>
        /// Owner bên nhận chấp nhận khoản dự án đã được bên cung cấp báo giao; việc chuyển giao thực hiện tại đây.
        /// </summary>
        /// <param name="newOwnerUserId">Owner dự án bên nhận; bỏ qua nếu chỉ thuê quyền sử dụng.</param>
        /// <param name="licenses">Mọi quyền sử dụng đã cấp cho dự án này.</param>
        /// <returns>Data là quyền sử dụng mới, hoặc null nếu dự án được chuyển công ty.</returns>
        public static ServiceResult<ProjectLicense?> Accept(EconomicContract contract, Guid itemId,
            Company provider, Company receiver, Guid actorUserId, Guid? newOwnerUserId,
            IReadOnlyCollection<ProjectLicense> licenses, DateTime nowUtc)
        {
            var item = contract?.Items.FirstOrDefault(i => i.Id == itemId);
            if (item is not { Kind: ExchangeKind.Project, ProjectDeal: { } deal } || provider is null ||
                receiver is null || item.ProviderCompanyId != provider.Id || receiver.Id == provider.Id ||
                (receiver.Id != contract!.CompanyAId && receiver.Id != contract.CompanyBId) ||
                !receiver.HasRole(actorUserId, CompanyType.Owner))
                return Fail(Denied);
            if (!contract.IsInForce(nowUtc) || item.Progress != ExchangeStatus.Delivered)
                return Fail("Hợp đồng hết hiệu lực hoặc khoản này chưa được bàn giao.");

            var project = provider.OwnedOrDevelopedProject(item.ReferenceId!.Value);
            if (project is null || project.IsTraining || project.IsOutsourced)
                return Fail("Bên cung cấp không có quyền chuyển giao dự án này.");

            var status = project.Project.ProjectStatus;
            var rightStatus = deal == ProjectDealType.DevelopmentHandover
                ? status is ProjectStatus.Pending or ProjectStatus.InProgress or ProjectStatus.Paused
                : status == ProjectStatus.Completed;
            if (!rightStatus) return Fail("Trạng thái dự án không phù hợp với hình thức trao đổi.");

            ProjectLicense? license = null;
            if (deal == ProjectDealType.UsageLicense)
            {
                if (item.LicenseEndsAtUtc is not { } endsAt || endsAt <= nowUtc)
                    return Fail("Thời hạn thuê đã qua.");
                license = ProjectLicense.Create(contract.Id, project.Id, receiver.Id, nowUtc, endsAt);
            }
            else
            {
                if (deal == ProjectDealType.Buyout &&
                    licenses.Any(l => l.CompanyProjectId == project.Id && l.EndsAtUtc > nowUtc))
                    return Fail("Dự án đang cho thuê, chưa thể bán đứt.");
                if (newOwnerUserId is not { } ownerId) return Fail("Phải chọn Owner dự án bên nhận.");
                var moved = provider.MoveProjectTo(receiver, project.Id, ownerId,
                    deal == ProjectDealType.DevelopmentHandover ? provider.Id : null);
                if (!moved.IsSuccess) return Fail(moved.Message);
            }

            item.Move(ExchangeStatus.Delivered, ExchangeStatus.Confirmed);
            return ServiceResult<ProjectLicense?>.Success(license);
        }

        /// <summary>
        /// Chủ sản phẩm nhận lại dự án khi đã hoàn thành/hủy, hợp đồng hết hiệu lực,
        /// hoặc bên phát triển không còn hoạt động.
        /// </summary>
        public static ServiceResult ReturnToProductOwner(EconomicContract contract, Company developer,
            Company productOwner, Guid companyProjectId, Guid ownerUserId, DateTime nowUtc)
        {
            var project = developer?.Projects.FirstOrDefault(p => p.Id == companyProjectId);
            if (project is null || productOwner is null || contract is null ||
                project.ProductOwnerCompanyId != productOwner.Id ||
                !productOwner.HasRole(ownerUserId, CompanyType.Owner) ||
                !contract.Items.Any(i => i.ReferenceId == companyProjectId &&
                    i.ProjectDeal == ProjectDealType.DevelopmentHandover))
                return ServiceResult.Forbidden(Denied);

            var finished = project.Project.ProjectStatus is ProjectStatus.Completed or ProjectStatus.Cancelled;
            if (!finished && contract.IsInForce(nowUtc) && developer!.Status == EntityStatus.Active)
                return ServiceResult.Conflict("Dự án đang được phát triển theo hợp đồng.");

            return developer!.MoveProjectTo(productOwner, companyProjectId, ownerUserId, null);
        }

        private static ServiceResult<ProjectLicense?> Fail(string message) =>
            ServiceResult<ProjectLicense?>.Failure(message);
    }
    #endregion
}
