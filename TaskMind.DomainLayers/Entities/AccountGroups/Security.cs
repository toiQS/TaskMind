using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;

namespace TaskMind.DomainLayers.Entities.AccountGroups
{
    /// <summary>Thông tin bảo mật của tài khoản.</summary>
    [Owned]
    public class Security
    {
        [Key]
        public Guid Id { get; private set; }
        public string PasswordHash { get; private set; } = string.Empty;
        [Column("RefreshToken")]
        public string RefreshTokenHash { get; private set; } = string.Empty;
        public string EmailVerificationTokenHash { get; private set; } = string.Empty;
        public DateTime? EmailVerificationTokenExpiresAtUtc { get; private set; }
        public string PasswordResetTokenHash { get; private set; } = string.Empty;
        public DateTime? PasswordResetTokenExpiresAtUtc { get; private set; }

        /// <summary>
        /// Thời điểm Refresh Token bị thu hồi. Null nghĩa là token chưa bị thu hồi.
        /// </summary>
        public DateTime? RevokeAt { get; private set; }
        public DateTime? RefreshTokenExpiresAtUtc { get; private set; }

        public bool IsRevoked => RevokeAt.HasValue;
        public bool IsRefreshTokenExpired =>
            RefreshTokenExpiresAtUtc.HasValue && RefreshTokenExpiresAtUtc.Value <= DateTime.UtcNow;

        private Security() { }

        private Security(Guid id, string passwordHash)
        {
            Id = id;
            PasswordHash = passwordHash;
            RefreshTokenHash = string.Empty;
            RevokeAt = null;
            RefreshTokenExpiresAtUtc = null;
        }

        /// <summary>Tạo thông tin bảo mật mới.</summary>
        public static ServiceResult<Security> Create(Guid id, string passwordHash)
        {
            if (string.IsNullOrWhiteSpace(passwordHash))
            {
                return ServiceResult<Security>.Failure("Mật khẩu băm không được để trống.");
            }


            var security = new Security(id, passwordHash);
            return ServiceResult<Security>.Success(security);
        }

        /// <summary>Đổi mật khẩu và thu hồi refresh token.</summary>
        public ServiceResult UpdatePassword(string newPasswordHash)
        {
            if (string.IsNullOrWhiteSpace(newPasswordHash))
            {
                return ServiceResult.Failure("Mật khẩu băm mới không được để trống.");
            }

            PasswordHash = newPasswordHash;
            RefreshTokenHash = string.Empty;
            RefreshTokenExpiresAtUtc = null;
            RevokeAt = DateTime.UtcNow;
            PasswordResetTokenHash = string.Empty;
            PasswordResetTokenExpiresAtUtc = null;
            return ServiceResult.Success();
        }

        /// <summary>Cấp mới refresh token.</summary>
        public ServiceResult RotateRefreshToken(string refreshTokenHash, DateTime expiresAtUtc)
        {
            if (string.IsNullOrWhiteSpace(refreshTokenHash))
            {
                return ServiceResult.Failure("Mã băm của refresh token không được để trống.");
            }
            if (expiresAtUtc <= DateTime.UtcNow)
                return ServiceResult.Failure("Thời hạn của refresh token phải ở tương lai.");

            RefreshTokenHash = refreshTokenHash;
            RevokeAt = null;
            RefreshTokenExpiresAtUtc = expiresAtUtc;

            return ServiceResult.Success();
        }

        /// <summary>Thu hồi refresh token.</summary>
        public ServiceResult RevokeRefreshToken()
        {
            RefreshTokenHash = string.Empty;
            RefreshTokenExpiresAtUtc = null;
            RevokeAt = DateTime.UtcNow;
            return ServiceResult.Success();
        }

        /// <summary>Phát hành mã xác minh email.</summary>
        public ServiceResult IssueEmailVerificationToken(string tokenHash, DateTime expiresAtUtc)
        {
            if (string.IsNullOrWhiteSpace(tokenHash) || expiresAtUtc <= DateTime.UtcNow)
                return ServiceResult.Failure("Mã xác minh email không hợp lệ.");

            EmailVerificationTokenHash = tokenHash;
            EmailVerificationTokenExpiresAtUtc = expiresAtUtc;
            return ServiceResult.Success();
        }

        /// <summary>Dùng mã xác minh email một lần.</summary>
        public ServiceResult ConsumeEmailVerificationToken(string tokenHash, DateTime nowUtc)
        {
            if (string.IsNullOrWhiteSpace(tokenHash) ||
                !string.Equals(EmailVerificationTokenHash, tokenHash, StringComparison.Ordinal) ||
                !EmailVerificationTokenExpiresAtUtc.HasValue ||
                EmailVerificationTokenExpiresAtUtc.Value <= nowUtc)
                return ServiceResult.Failure("Mã xác minh email không hợp lệ hoặc đã hết hạn.");

            EmailVerificationTokenHash = string.Empty;
            EmailVerificationTokenExpiresAtUtc = null;
            return ServiceResult.Success();
        }

        /// <summary>Phát hành mã đặt lại mật khẩu.</summary>
        public ServiceResult IssuePasswordResetToken(string tokenHash, DateTime expiresAtUtc)
        {
            if (string.IsNullOrWhiteSpace(tokenHash) || expiresAtUtc <= DateTime.UtcNow)
                return ServiceResult.Failure("Mã đặt lại mật khẩu không hợp lệ.");

            PasswordResetTokenHash = tokenHash;
            PasswordResetTokenExpiresAtUtc = expiresAtUtc;
            return ServiceResult.Success();
        }

        /// <summary>Dùng mã đặt lại mật khẩu một lần.</summary>
        public ServiceResult ConsumePasswordResetToken(string tokenHash, DateTime nowUtc)
        {
            if (string.IsNullOrWhiteSpace(tokenHash) ||
                !string.Equals(PasswordResetTokenHash, tokenHash, StringComparison.Ordinal) ||
                !PasswordResetTokenExpiresAtUtc.HasValue ||
                PasswordResetTokenExpiresAtUtc.Value <= nowUtc)
                return ServiceResult.Failure("Mã đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.");

            PasswordResetTokenHash = string.Empty;
            PasswordResetTokenExpiresAtUtc = null;
            return ServiceResult.Success();
        }

        /// <summary>Xóa mã xác minh email.</summary>
        public void ClearEmailVerificationToken()
        {
            EmailVerificationTokenHash = string.Empty;
            EmailVerificationTokenExpiresAtUtc = null;
        }

    }

}