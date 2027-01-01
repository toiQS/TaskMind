using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.ProjectGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ContractGroups;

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
