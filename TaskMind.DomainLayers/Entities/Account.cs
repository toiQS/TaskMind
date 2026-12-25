using System;
using System.Collections.Generic;
using System.Text;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.Personals
{
    /// <summary>Tài khoản người dùng, gồm hồ sơ và thông tin bảo mật.</summary>
    public abstract class Account : EntityBase
    {
        public Profile Profile { get; private set; } = null!;
        public Security Security { get; private set; } = null!;
        public bool IsVerified { get; protected set; } = false;
        /// <summary>Khởi tạo hồ sơ và thông tin bảo mật cho tài khoản mới.</summary>
        protected ServiceResult InitializeWithCredentials(
          string citizenId,
          string email,
          string passwordHash)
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
            IsVerified = false;
            Profile = profileResult.Data!;
            Security = securityResult.Data!;

            return ServiceResult.Success("Khởi tạo tài khoản thành công.");
        }

        /// <summary>Đánh dấu tài khoản đã được xác minh.</summary>
        public ServiceResult Verify()
        {
            if (IsVerified)
                return ServiceResult.Failure("Tài khoản đã được xác minh.");

            IsVerified = true;
            MarkUpdated();
            return ServiceResult.Success("Xác minh tài khoản thành công.");
        }
    }
}