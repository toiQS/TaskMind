using System.ComponentModel.DataAnnotations;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Commons
{
    /// <summary>Lớp cơ sở cho các thực thể trong miền nghiệp vụ.</summary>
    public abstract class EntityBase
    {
        [Key]
        public Guid Id { get; private init; } = Guid.NewGuid();
        public DateTime CreateAt { get; private set; } = DateTime.UtcNow;
        public DateTime UpdateAt { get; private set; } = DateTime.UtcNow;
        public EntityStatus Status { get; private set; }

        /// <summary>Tăng sau mỗi thay đổi nghiệp vụ để phát hiện dữ liệu đã bị thay đổi từ nơi khác.</summary>
        public long Version { get; private set; } = 1;

        /// <summary>So phiên bản người dùng đã mở với phiên bản hiện tại.</summary>
        public ServiceResult CheckVersion(long expectedVersion) =>
            Version == expectedVersion
                ? ServiceResult.Success()
                : ServiceResult.Conflict("Dữ liệu đã được người khác thay đổi. Hãy tải lại rồi thử lại.");
        protected EntityBase() : this(EntityStatus.Active) { }

        protected EntityBase(EntityStatus initialStatus)
        {
            if (initialStatus is not (EntityStatus.Active or EntityStatus.Pending))
                throw new ArgumentOutOfRangeException(nameof(initialStatus),
                    "Trạng thái khởi tạo không hợp lệ.");

            Status = initialStatus;
        }

        /// <summary>Chuyển thực thể sang trạng thái mới.</summary>
        public ServiceResult UpdateStatus(EntityStatus status)
        {
            if (!Enum.IsDefined(status) || status == EntityStatus.None)
                return ServiceResult.Failure("Trạng thái không hợp lệ.");

            if (Status == status)
                return ServiceResult.Success("Trạng thái không thay đổi.");

            // Thực thể đã xóa thì không được chuyển sang trạng thái khác
            if (Status == EntityStatus.Deleted)
                return ServiceResult.Conflict("Không thể thay đổi trạng thái của dữ liệu đã xóa.");

            Status = status;
            MarkUpdated();
            return ServiceResult.Success("Cập nhật trạng thái thành công.");
        }

        /// <summary>Ghi nhận thời điểm thực thể vừa được thay đổi.</summary>
        protected void MarkUpdated()
        {
            Version++;
            UpdateAt = DateTime.UtcNow;
        }
    }
}