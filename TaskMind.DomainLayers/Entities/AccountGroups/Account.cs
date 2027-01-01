using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.AccountGroups;

    /// <summary>Tài khoản người dùng, gồm hồ sơ và thông tin bảo mật.</summary>
    public abstract class Account : EntityBase
    {
        public Profile Profile { get; private set; } = null!;
        public Security Security { get; private set; } = null!;
        public bool IsVerified { get; private set; }

        protected Account() : base(EntityStatus.Pending) { }

        /// <summary>Khởi tạo hồ sơ và thông tin bảo mật cho tài khoản mới.</summary>
        protected ServiceResult InitializeWithCredentials(string citizenId, string email, string passwordHash)
        {
            // Chỉ được khởi tạo một lần để không ghi đè thông tin đã có
            if (Profile is not null || Security is not null)
                return ServiceResult.Conflict("Tài khoản đã được khởi tạo.");

            var profileResult = Profile.CreateProfile(Id, email, citizenId);
            if (!profileResult.IsSuccess)
                return ServiceResult.Failure(profileResult.Message);

            var securityResult = Security.Create(Id, passwordHash);
            if (!securityResult.IsSuccess)
                return ServiceResult.Failure(securityResult.Message);

            Profile = profileResult.Data!;
            Security = securityResult.Data!;
            return ServiceResult.Success("Khởi tạo tài khoản thành công.");
        }

        /// <summary>Xác minh tài khoản đang chờ.</summary>
        public ServiceResult Verify()
        {
            if (IsVerified)
                return ServiceResult.Failure("Tài khoản đã được xác minh.");
            // Không để việc xác minh vô tình mở khóa tài khoản
            if (Status != EntityStatus.Pending)
                return ServiceResult.Conflict("Chỉ xác minh được tài khoản đang chờ.");

            var result = UpdateStatus(EntityStatus.Active);
            if (!result.IsSuccess) return result;

            IsVerified = true;
            return ServiceResult.Success("Xác minh tài khoản thành công.");
        }

        /// <summary>Xác minh tài khoản bằng mã gửi qua email.</summary>
        public ServiceResult VerifyEmail(string tokenHash)
        {
            if (IsVerified || Status != EntityStatus.Pending)
                return ServiceResult.Conflict("Tài khoản không ở trạng thái chờ xác minh.");

            var result = Security.ConsumeEmailVerificationToken(tokenHash, DateTime.UtcNow);
            return result.IsSuccess ? Verify() : result;
        }

        /// <summary>Đổi mật khẩu.</summary>
        public ServiceResult ChangePassword(string newPasswordHash)
        {
            if (Status != EntityStatus.Active)
                return ServiceResult.Forbidden("Tài khoản không hoạt động.");

            var result = Security.UpdatePassword(newPasswordHash);
            if (result.IsSuccess) MarkUpdated();
            return result;
        }

        /// <summary>Đặt lại mật khẩu bằng mã một lần.</summary>
        public ServiceResult ResetPassword(string tokenHash, string newPasswordHash)
        {
            if (Status != EntityStatus.Active)
                return ServiceResult.Forbidden("Tài khoản không hoạt động.");
            // Kiểm tra trước để không làm mất mã khi mật khẩu mới không hợp lệ
            if (string.IsNullOrWhiteSpace(newPasswordHash))
                return ServiceResult.Failure("Mật khẩu băm mới không được để trống.");

            var result = Security.ConsumePasswordResetToken(tokenHash, DateTime.UtcNow);
            return result.IsSuccess ? ChangePassword(newPasswordHash) : result;
        }

        /// <summary>Cấp refresh token khi đăng nhập hoặc làm mới phiên.</summary>
        public ServiceResult IssueRefreshToken(string tokenHash, DateTime expiresAtUtc)
        {
            if (Status != EntityStatus.Active)
                return ServiceResult.Forbidden("Tài khoản không hoạt động.");

            return Security.RotateRefreshToken(tokenHash, expiresAtUtc);
        }

        /// <summary>Khóa tài khoản và thu hồi phiên đăng nhập.</summary>
        public ServiceResult Block()
        {
            var result = UpdateStatus(EntityStatus.Blocked);
            if (result.IsSuccess) Security.RevokeRefreshToken();
            return result;
        }

        /// <summary>Mở khóa tài khoản.</summary>
        public ServiceResult Unblock()
        {
            if (Status != EntityStatus.Blocked)
                return ServiceResult.Conflict("Tài khoản không bị khóa.");

            return UpdateStatus(IsVerified ? EntityStatus.Active : EntityStatus.Pending);
        }

        /// <summary>Xóa mềm tài khoản.</summary>
        public ServiceResult Delete()
        {
            var result = UpdateStatus(EntityStatus.Deleted);
            if (result.IsSuccess) Security.RevokeRefreshToken();
            return result;
        }
    }
